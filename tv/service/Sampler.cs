using System;
using System.Diagnostics;
using System.Threading;
using System.Runtime.InteropServices;
using Service;

namespace HueSyncProbe
{
    static partial class Sampler
    {
        [DllImport("libdl.so.2")] static extern IntPtr dlopen(string name,int flags);
        [DllImport("libdl.so.2")] static extern IntPtr dlsym(IntPtr lib,string symbol);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int Capture(int w,int h,IntPtr info);
        static bool _running => true; // cancellation is per session
        /// What the session is doing, to name the culprit when a stop hangs.
        internal static volatile string Step = "idle";
        static int Clamp(int x,int a,int b) => Math.Max(a,Math.Min(x,b));

        internal static void Stream(Settings s, ImagePacket image, Action<string> send, Action<string,string> log, CancellationToken token)
        {
            if(IntPtr.Size!=4) throw new PlatformNotSupportedException("32-bit Samsung ABI required");
            int w=s.CaptureWidth,h=w*9/16;
            var clock=new Stopwatch();
            Action<int,int,byte[]> edges=(hc,vc,ring)=>{
                clock.Restart();
                Images.Edges(ring,hc,vc,image.Bytes,image.Pixels,s.Width,s.Height);
                Step="sending"; send("Edge colours"); Step="edge colours";
                token.WaitHandle.WaitOne(Math.Max(0,(1000+s.Fps-1)/s.Fps-(int)clock.ElapsedMilliseconds));
            };
            var lib=dlopen("/usr/lib/libsec-video-capture.so.0",2);
            if(lib==IntPtr.Zero) lib=dlopen("/usr/lib/libsec-video-capture.so.0.1.0",2);
            IntPtr yp=IntPtr.Zero,uvp=IntPtr.Zero,info=IntPtr.Zero;
            _protectedActive=false;
            try
            {
                var sym=lib==IntPtr.Zero?IntPtr.Zero:dlsym(lib,"secvideo_api_capture_screen");
                if(sym==IntPtr.Zero)
                {
                    RunSamplerOnly(edges,log,token,()=>true);
                    if(!token.IsCancellationRequested) throw new NotSupportedException("Capture unavailable");
                    return;
                }
                var capture=(Capture)Marshal.GetDelegateForFunctionPointer(sym,typeof(Capture));
                var y=new byte[w*h]; var uv=new byte[w*h/2]; var words=new int[23];
                yp=Marshal.AllocHGlobal(1280*720); uvp=Marshal.AllocHGlobal(1280*720/2);
                info=Marshal.AllocHGlobal(words.Length*4);
                words[0]=y.Length; words[1]=uv.Length; words[2]=w; words[3]=h;
                words[4]=yp.ToInt32(); words[5]=uvp.ToInt32();
                var gate=new CaptureResultGate(); int refused=0;
                var ring=new byte[2*(16+9)*3];
                while(!token.IsCancellationRequested)
                {
                    clock.Restart();
                    Marshal.Copy(words,0,info,words.Length);
                    long t=Stopwatch.GetTimestamp();
                    Step="capture";
                    int ret=capture(w,h,info);
                    Step="processing";
                    bool valid=gate.Process(ret,Marshal.ReadInt32(info,8),Marshal.ReadInt32(info,12),Marshal.ReadInt32(info,24),
                        w,h,t,Stopwatch.GetTimestamp(),()=>{
                            if(token.IsCancellationRequested || Marshal.ReadInt32(info,0)!=y.Length || Marshal.ReadInt32(info,4)!=uv.Length) return false;
                            Marshal.Copy(yp,y,0,y.Length); Marshal.Copy(uvp,uv,0,uv.Length);
                            Images.Nv12(y,uv,w,h,image.Bytes,image.Pixels,s.Width,s.Height);
                            Step="sending"; send("Full image"); return true;
                        });
                    if((!valid || Marshal.ReadInt32(info,0)!=y.Length || Marshal.ReadInt32(info,4)!=uv.Length) && gate.Attempts%50==1) log("Capture","Image refused or invalid metadata ("+ret+")");
                    if(ret!=CopyProtected){refused=0;_protectedActive=false;}
                    else if(++refused>=RefusalsBeforeSampler)
                    {
                        Step="edge colours";
                        // Edge frames are already paced; go straight back to one full-frame attempt.
                        if(FollowProtectedPicture(edges,log,token,()=>true,16,9,ring)) continue;
                    }
                    Step="waiting";
                    token.WaitHandle.WaitOne(gate.DelayMs((1000+s.Fps-1)/s.Fps,(int)clock.ElapsedMilliseconds));
                }
            }
            finally
            {
                Step="closing capture";
                if(info!=IntPtr.Zero) Marshal.FreeHGlobal(info);
                if(uvp!=IntPtr.Zero) Marshal.FreeHGlobal(uvp);
                if(yp!=IntPtr.Zero) Marshal.FreeHGlobal(yp);
                // Leave the firmware library loaded, as Overscan does: unloading it
                // on every stop is not known to be safe.
                Step="closing connection";
            }
        }
    }
}
