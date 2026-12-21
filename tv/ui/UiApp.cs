using System;
using System.Diagnostics;
using System.Linq;
using Service;
using Tizen.Applications;
using Tizen.NUI;
using Tizen.NUI.BaseComponents;
using NuiTimer = Tizen.NUI.Timer;

class UiApp : NUIApplication
{
    readonly string[] labels={"Adresse IP · octet 1","Octet 2","Octet 3","Octet 4","Port TCP","Priorité","Largeur RGB24","Images/s maximum","Largeur de capture","Démarrer","Démarrer + reprise à distance","Arrêter","Actualiser"};
    int[] values={192,168,1,10,19400,150,96,10,640};
    readonly int[] max={255,255,255,255,65535,250,320,30,640};
    readonly int[] min={0,0,0,0,1,50,64,1,320};
    int row; string digits="", state=""; TextLabel label;
    private NuiTimer resumeTimer;
    private readonly Stopwatch resumeWait = new Stopwatch();
    private bool waitingForImage;
    private bool resumeRequestPending;
    string Spec()=>string.Join(".",values.Take(4))+" "+string.Join(" ",values.Skip(4));
    protected override void OnCreate()
    {
        base.OnCreate();
        if(Preference.Contains("settings"))
        {
            string saved=Preference.Get<string>("settings");
            try{new Settings(saved); values=saved.Replace("."," ").Split((char)32).Select(int.Parse).ToArray();}catch(FormatException){}
        }
        var win=Window.Instance; var size=win.WindowSize;
        label=new TextLabel("") {Size2D=size,MultiLine=true,PixelSize=size.Height/24f,TextColor=Color.White,
            HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center};
        win.Add(label); win.KeyEvent+=KeyEvent; Draw();
        resumeTimer = new NuiTimer(500);
        resumeTimer.Tick += CheckResume;
        resumeWait.Start();
        resumeTimer.Start();
        Send("panel_opened");
    }

    private bool CheckResume(object sender, NuiTimer.TickEventArgs e)
    {
        if (resumeWait.Elapsed >= TimeSpan.FromSeconds(10))
        {
            CancelAutoClose();
            Draw();
            return false;
        }
        if (waitingForImage && !resumeRequestPending)
        {
            resumeRequestPending = true;
            Send("resume_status");
        }
        return resumeWait.IsRunning;
    }

    private void CancelAutoClose()
    {
        resumeWait.Stop();
        resumeTimer?.Stop();
        waitingForImage = false;
    }

    private static bool IsTrue(AppControl reply, string key) =>
        reply != null && reply.ExtraData.TryGet(key, out string value) && value == "true";

    private void OnReply(string command, AppControl reply)
    {
        resumeRequestPending = false;
        state = reply != null && reply.ExtraData.TryGet("state", out string message)
            ? message : "Service indisponible";
        if (resumeWait.IsRunning && command == "panel_opened")
        {
            waitingForImage = IsTrue(reply, "resuming");
            if (!waitingForImage) CancelAutoClose();
        }
        if (waitingForImage && IsTrue(reply, "image_acknowledged"))
        {
            CancelAutoClose();
            Exit();
            return;
        }
        Draw();
    }
    void Draw()
    {
        string lines=string.Join("\n",labels.Select((l,i)=>(row==i?"›  ":"")+l+(i<9?"     "+values[i]:"")));
        string hint = waitingForImage ? "Reprise du flux… Appuyez sur une flèche pour garder le panneau ouvert."
            : "↑ ↓ choisir     ← → modifier     OK appliquer     Retour quitter";
        label.Text="Overscan-HyperHDR\n"+string.Join(".",values.Take(4))+"   ·   "+state+"\n\n"+lines+"\n\n"+hint;
    }
    void Send(string cmd)
    {
        try
        {
            var r=new AppControl{ApplicationId="org.overscan.hyperhdr.service",Operation=AppControlOperations.Default};
            r.ExtraData.Add("command",cmd);
            if(cmd=="start" || cmd=="start_remote"){new Settings(Spec()); Preference.Set("settings",Spec()); r.ExtraData.Add("settings",Spec());}
            AppControl.SendLaunchRequest(r, (a, reply, result) => OnReply(cmd, reply));
        }
        catch(Exception ex){CancelAutoClose();state=ex.Message;Draw();}
    }
    void KeyEvent(object sender,Window.KeyEventArgs e)
    {
        if(e.Key.State!=Key.StateType.Down)return;
        CancelAutoClose();
        string key=e.Key.KeyPressedName;
        if(key=="XF86Back"||key=="Escape"||key=="Back"||key=="BackSpace"){Exit();return;}
        if(key.StartsWith("KP_"))key=key.Substring(3);
        if(key.Length==1 && char.IsDigit(key[0]) && row<9 && row!=6 && row!=8)
        {
            digits+=key; if(!int.TryParse(digits,out int n)||n>max[row]){digits=key;n=int.Parse(key);}
            if(n>=min[row]) values[row]=n;
        }
        else
        {
            digits="";
            if(key=="Down")row=(row+1)%labels.Length;
            if(key=="Up")row=(row+labels.Length-1)%labels.Length;
            if((key=="Left"||key=="Right")&&row<9)
            {
                int d=key=="Left"?-1:1;
                if(row==6 || row==8)
                {
                    int[] opts=row==6?new[]{64,96,160,320}:new[]{320,640};
                    values[row]=opts[(Array.IndexOf(opts,values[row])+d+opts.Length)%opts.Length];
                }
                else values[row]=Math.Min(max[row],Math.Max(min[row],values[row]+d));
            }
            if(key=="Return"||key=="Enter"||key=="Select")
            {
                switch (row)
                {
                    case 9: Send("start"); break;
                    case 10: Send("start_remote"); break;
                    case 11: Send("stop"); break;
                    case 12: Send("status"); break;
                    default: row++; break;
                }
            }
        }
        Draw();
    }
    protected override void OnTerminate()
    {
        CancelAutoClose();
        resumeTimer?.Dispose();
        base.OnTerminate();
    }
    static void Main(string[] args)=>new UiApp().Run(args);
}
