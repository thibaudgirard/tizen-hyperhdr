using System;
using System.IO;
using System.Net.Sockets;
using System.Threading;
using Google.FlatBuffers;

namespace Service
{
    public sealed class ImagePacket
    {
        public readonly byte[] Bytes;
        public readonly int Pixels;
        public ImagePacket(int width, int height)
        {
            Bytes=HyperHdrProtocol.Frame(HyperHdrProtocol.EncodeRawImage(new byte[checked(width*height*3)], width,height));
            var b=new ByteBuffer(Bytes);
            var request=new Table(4+b.GetInt(4),b);
            var image=Child(request,6,b);
            var raw=Child(image,6,b);
            Pixels=raw.__vector(raw.__offset(4));
        }
        static Table Child(Table t,int slot, ByteBuffer b)
        {
            int p=t.bb_pos+t.__offset(slot);
            return new Table(p+b.GetInt(p),b);
        }
    }
    public sealed class Connection : IDisposable
    {
        readonly TcpClient client=new TcpClient();
        readonly byte[] prefix=new byte[4];
        NetworkStream stream;
        public void Open(Settings s, CancellationToken token)
        {
            client.NoDelay=true; client.SendTimeout=2000; client.ReceiveTimeout=2000;
            var connecting=client.ConnectAsync(s.Host,s.Port);
            if (!connecting.Wait(3000,token)) throw new IOException("Délai de connexion dépassé");
            stream=client.GetStream();
            if (Exchange(HyperHdrProtocol.Frame(HyperHdrProtocol.EncodeRegister("Overscan-HyperHDR",s.Priority))).Registered!=s.Priority)
                throw new IOException("Priorité refusée");
        }
        void Read(byte[] data)
        {
            for(int n=0;n<data.Length;)
            {
                int k=stream.Read(data,n,data.Length-n);
                if(k==0) throw new EndOfStreamException();
                n+=k;
            }
        }
        public HyperHdrProtocol.Reply Exchange(byte[] packet)
        {
            stream.Write(packet,0,packet.Length);
            Read(prefix);
            int size=HyperHdrProtocol.ReadLength(prefix);
            if(size<8 || size>65536) throw new IOException("Longueur de réponse invalide");
            var body=new byte[size]; Read(body);
            var reply=HyperHdrProtocol.DecodeReply(body);
            if(!string.IsNullOrEmpty(reply.Error)) throw new IOException(reply.Error);
            return reply;
        }
        public void Dispose() => client.Close();
    }
}
