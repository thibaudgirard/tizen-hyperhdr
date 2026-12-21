using System;
using System.Threading;
namespace Service
{
    public static class Session
    {
        public static void Run(Settings s, Action<ImagePacket,Action<string>,CancellationToken> produce,
                               Action<string> status, CancellationToken token)
    {
            int delay=500;
            var image=new ImagePacket(s.Width,s.Height);
            while(!token.IsCancellationRequested)
            {
                try
                {
                    using(var c=new Connection())
                    using(token.Register(c.Dispose))
                    {
                        status("Connecting"); c.Open(s,token); status("Connected, waiting for capture");
                        produce(image,mode=>{
                            c.Exchange(image.Bytes);
                            status(mode); delay=500;
                        },token);
                    }
                }
                catch(Exception ex)
                {
                    if(token.IsCancellationRequested) break;
                    status(ex.GetBaseException().Message);
                    token.WaitHandle.WaitOne(delay); delay=Math.Min(8000,2*delay);
                }
            }
        }
    }
}
