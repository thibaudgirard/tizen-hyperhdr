using System;
using System.Threading;
using Tizen.Applications;
using Service;

namespace HueSyncProbe
{
    class ServiceApp : ServiceApplication
    {
        CancellationTokenSource stop;
        Thread worker;
        volatile string state="Stopped";
        private string active = "";
        private volatile bool stopping;
        private const int StopLimitMs = 5000;
        private const string ForcedStop = "forced_stop";
        private bool resumeOnPanelOpen;
        private volatile bool imageAcknowledged;
        // A launcher may start this process. Only the bundled UI can save or
        // change the endpoint and opt in to starting the capture on launch.
        private const string ResumeSettings = "remote_launch_settings";

        protected override void OnCreate()
        {
            base.OnCreate();
            Tizen.Log.Info("OverscanHDR", "Service started");
            ResetSamplerGuard();
            try
            {
                if (!Preference.Contains(ResumeSettings)) return;
                string saved = Preference.Get<string>(ResumeSettings);
                if (!string.IsNullOrEmpty(saved))
                {
                    Start(new Settings(saved));
                    resumeOnPanelOpen = true;
                }
            }
            catch (Exception ex)
            {
                state = ex.Message;
                Tizen.Log.Warn("OverscanHDR", state);
            }
        }

        // Must run before the capture thread can load the sampler.
        private static void ResetSamplerGuard()
        {
            var outcome = SamplerGuard.Outcome.NothingToClear; string step = null; Exception failure = null;
            try { outcome = SamplerGuard.ResetOncePerBoot(BootIdentity.Current(), out step); }
            catch (Exception ex) { failure = ex; }
            Tizen.Log.Info("OverscanHDR", SamplerGuard.Describe(outcome, step, failure));
        }

        void Start(Settings s)
        {
            if(worker!=null && worker.IsAlive) throw new InvalidOperationException("Stop the current session first");
            stop?.Dispose(); stop=new CancellationTokenSource();
            var token=stop.Token;
            imageAcknowledged = false;
            stopping = false;
            worker=new Thread(()=>{
                Action<string> update=message=>{
                    if(state!=message) Tizen.Log.Info("OverscanHDR",message);
                    state=message;
                };
                var elapsed=System.Diagnostics.Stopwatch.StartNew();
                int acknowledged=0;
                Session.Run(s,(image,send,t)=>Sampler.Stream(s,image,mode=>{
                    send(mode);
                    imageAcknowledged = true;
                    acknowledged++;
                    if(elapsed.ElapsedMilliseconds>=10000)
                    {
                        Tizen.Log.Info("OverscanHDR",mode+" · "+(acknowledged/elapsed.Elapsed.TotalSeconds).ToString("F1")+" images/s confirmed");
                        acknowledged=0; elapsed.Restart();
                    }
                },(tag,msg)=>update(msg),t),update,token);
                state="Stopped";
            }){IsBackground=true};
            active=s.Spec; state="Starting"; worker.Start();
        }
        // A native capture call or a socket can hang, and a thread cannot be aborted.
        // Never wait for either on the main thread, and end the process if the
        // worker does not finish: the next request starts a fresh service.
        private void Stop()
        {
            if (worker == null || !worker.IsAlive || stopping) return;
            stopping = true;
            var source = stop; var thread = worker;
            new Thread(() => { try { source.Cancel(); } catch (Exception ex) { Tizen.Log.Warn("OverscanHDR", ex.Message); } }) { IsBackground = true }.Start();
            new Thread(() =>
            {
                if (thread.Join(StopLimitMs))
                {
                    try { if (Preference.Contains(ForcedStop)) Preference.Remove(ForcedStop); } catch (Exception) { }
                    return;
                }
                string step = Sampler.Step;
                Tizen.Log.Error("OverscanHDR", "Stop took too long during: " + step);
                try { Preference.Set(ForcedStop, step); } catch (Exception) { }
                System.Diagnostics.Process.GetCurrentProcess().Kill();
            }) { IsBackground = true }.Start();
        }

        protected override void OnAppControlReceived(AppControlReceivedEventArgs e)
        {
            base.OnAppControlReceived(e);
            var r=e.ReceivedAppControl; var reply=new AppControl();
            try
            {
                if(r.CallerApplicationId!="org.overscan.hyperhdr.ui") throw new UnauthorizedAccessException();
                r.ExtraData.TryGet("command",out string cmd);
                if ((cmd == "start" || cmd == "start_remote") &&
                    r.ExtraData.TryGet("settings", out string spec))
                {
                    var settings = new Settings(spec);
                    Start(settings);
                    Preference.Set(ResumeSettings, cmd == "start_remote" ? spec : "");
                }
                if (cmd == "stop")
                {
                    Preference.Set(ResumeSettings, "");
                    Stop();
                }
                if (cmd == "resume_on" && worker != null && worker.IsAlive) Preference.Set(ResumeSettings, active);
                if (cmd == "resume_off") Preference.Set(ResumeSettings, "");
                if (cmd == "panel_opened" && resumeOnPanelOpen)
                {
                    // Already streaming since boot: somebody opened the panel to use it.
                    if (!imageAcknowledged) reply.ExtraData.Add("resuming", "true");
                    resumeOnPanelOpen = false;
                }
                if (imageAcknowledged && !stopping)
                    reply.ExtraData.Add("image_acknowledged", "true");
                bool running = worker != null && worker.IsAlive;
                reply.ExtraData.Add("state",state);
                reply.ExtraData.Add("running", running ? "true" : "false");
                reply.ExtraData.Add("stopping", running && stopping ? "true" : "false");
                if (Preference.Contains(ForcedStop)) reply.ExtraData.Add("forced_stop", Preference.Get<string>(ForcedStop));
                reply.ExtraData.Add("active", running ? active : "");
                reply.ExtraData.Add("resume", Preference.Contains(ResumeSettings)
                    && !string.IsNullOrEmpty(Preference.Get<string>(ResumeSettings)) ? "true" : "false");
            }
            catch(Exception ex){ reply.ExtraData.Add("error",ex.Message); }
            if(r.IsReplyRequest) r.ReplyToLaunchRequest(reply,AppControlReplyResult.Succeeded);
        }
        protected override void OnTerminate(){Stop(); base.OnTerminate();}
        static void Main(string[] args)=>new ServiceApp().Run(args);
    }
}
