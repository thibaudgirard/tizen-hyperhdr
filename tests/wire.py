"""Independent schema reader and a TCP peer which drops the first session."""
import os, socket, struct, subprocess, sys
from pathlib import Path

def exact(s, n):
    data = bytearray()
    while len(data) < n:
        chunk = s.recv(n-len(data))
        if not chunk:
            raise EOFError()
        data.extend(chunk)
    return data

def packet(s):
    n, = struct.unpack(">I", exact(s,4))
    assert n <= 1024*1024
    return exact(s,n)

def field(buf, table, i):
    v = table - struct.unpack_from("<i",buf,table)[0]
    return table + struct.unpack_from("<H",buf,v+4+2*i)[0]

def deref(buf,p):
    return p + struct.unpack_from("<I",buf,p)[0]

def command(buf,kind):
    t = deref(buf,0)
    assert buf[field(buf,t,0)] == kind
    return deref(buf,field(buf,t,1))

def integer(buf,p):
    return struct.unpack_from("<i",buf,p)[0]

def ack(s):
    # Reply with only field 2 (registered = 150); split the length prefix.
    body = struct.pack("<I5H2xii",16,10,8,0,0,4,12,150)
    head = struct.pack(">I",len(body))
    s.sendall(head[:2]); s.sendall(head[2:]+body)

with socket.socket() as server:
    server.bind(("127.0.0.1",0)); server.listen(); server.settimeout(12)
    root = Path(__file__).resolve().parents[1]
    dll = root/"tests/bin/Release/net6.0/Tests.dll"
    with subprocess.Popen([sys.argv[1] if len(sys.argv)>1 else "dotnet",dll,str(server.getsockname()[1])]) as proc:
        for i in range(2):
            with server.accept()[0] as s:
                s.settimeout(3)
                buf = packet(s); reg = command(buf,4)
                assert integer(buf,field(buf,reg,1)) == 150
                st = deref(buf,field(buf,reg,0))
                assert buf[st+4:st+4+integer(buf,st)] == b"Overscan-HyperHDR"
                ack(s)
                buf = packet(s); image = command(buf,2)
                assert buf[field(buf,image,0)] == 1 and integer(buf,field(buf,image,2)) == 1500
                raw = deref(buf,field(buf,image,1))
                assert [integer(buf,field(buf,raw,j)) for j in (1,2)] == [64,36]
                vec = deref(buf,field(buf,raw,0)); n = integer(buf,vec)
                assert n == 64*36*3 and buf[vec+4:vec+4+n] == (bytes(96)+bytes([255])*96)*36
                if i: ack(s)
        assert proc.wait(timeout=5) == 0
print("OK — RGB24, orientation, contrôle de capture, protocole, reconnexion et réinscription")
