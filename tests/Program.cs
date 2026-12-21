using System;
using System.Linq;
using System.Threading;
using HueSyncProbe;
using Service;

class Tests
{
    static void Check(bool v){if(!v)throw new Exception("Test failed");}
    static void Main(string[] args)
    {
        SamplerTests.Run();
        PanelTests.Run();
        var gate=new CaptureResultGate();
        foreach(var v in new[]{(-4,2,2,0),(0,1,2,0),(0,2,2,1)})
            Check(!gate.Process(v.Item1,v.Item2,v.Item3,v.Item4,2,2,0,1,()=>throw new Exception()));
        var s=new Settings("127.0.0.1 "+args[0]+" 150 64 10 320");
        foreach(var bad in new[]{"abc 19400 150 96 10 640","127.0.0.1 0 150 96 10 640","127.0.0.1 19400 251 96 10 640"})
        {
            try{new Settings(bad); throw new Exception();}catch(FormatException){}
        }
        byte[] rgb=new byte[12];
        Images.Nv12(new byte[]{16,235,16,235},new byte[]{128,128},2,2,rgb,0,2,2);
        Check(rgb.SequenceEqual(new byte[]{0,0,0,255,255,255,0,0,0,255,255,255}));
        Images.Nv12(new byte[]{81,81,81,81},new byte[]{90,240},2,2,rgb,0,2,2);
        Check(rgb[0]==255 && rgb[1]==0 && rgb[2]==0);
        byte[] edges=new byte[5*5*3];
        Images.Edges(new byte[]{255,0,0,0,255,0,0,0,255,255,255,255},1,1,edges,0,5,5);
        Check(edges[6]==255 && edges[(2*5+4)*3+1]==255 && edges[22*3+2]==255 && edges[10*3+1]==255);
        using var cts=new CancellationTokenSource(10000);
        int delivered=0;
        Session.Run(s,(image,send,token)=>{
            Images.Nv12(new byte[]{16,235,16,235},new byte[]{128,128},2,2,image.Bytes,image.Pixels,s.Width,s.Height);
            send("test"); delivered++; cts.Cancel();
        },Console.WriteLine,cts.Token);
        Check(delivered==1);
    }
}
