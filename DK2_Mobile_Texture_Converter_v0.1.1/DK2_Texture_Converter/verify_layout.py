"""Independent arithmetic and byte layout checks, not execution of the C# code."""
import struct

def level(w, h):
    return ((w + 7) // 8) * ((h + 7) // 8) * 16

def chain(w,h):
    result=[]
    while True:
        result.append(level(w,h))
        if w==h==1: return result
        w,h=max(1,w//2),max(1,h//2)

assert level(168,104)==4368
assert 148+level(168,104)==4516
assert 16+level(168,104)==4384
assert level(9,9)==64
assert chain(9,5)==[32,16,16,16]
assert sum(chain(9,5))==80
assert level(2048,2048)==1048576
h=bytearray(148)
for offset,value in {0:0x20534444,4:124,8:0x81007,12:104,16:168,20:4368,28:1,76:32,80:4,84:0x30315844,108:0x1000,128:162,132:3,140:1}.items():
    struct.pack_into('<I',h,offset,value)
assert h[:4]==b'DDS ' and h[84:88]==b'DX10' and h[128:132]==b'\xa2\x00\x00\x00'
a=struct.pack('<I',0x5CA1AB13)+bytes([8,8,1])+b''.join(n.to_bytes(3,'little') for n in [168,104,1])
assert len(a)==16 and a[:4]==b'\x13\xab\xa1\x5c'
print('PASS: independent ASTC/DDS layout and size checks (not C# execution).')
