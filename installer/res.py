# res.py <out.res> <version like 1.0.1945> <title> <file name>: icon, manifest and version of the exe as one Win32 resource file (mcs takes either an icon or a .res)
import sys, struct
out, ver, title, name = sys.argv[1:5]; D = sys.path[0] + '/'
def res(t, n, data, lang=0): h = struct.pack('<HHHH', 0xFFFF, t, 0xFFFF, n) + struct.pack('<IHHII', 0, 0x1030, lang, 0, 0); return struct.pack('<II', len(data), 8 + len(h)) + h + data + b'\0' * (-len(data) % 4)
b = struct.pack('<IIHHHHIHHII', 0, 32, 0xFFFF, 0, 0xFFFF, 0, 0, 0, 0, 0, 0)
ico = open(D + 'setup.ico', 'rb').read(); n = struct.unpack_from('<H', ico, 4)[0]; group = struct.pack('<HHH', 0, 1, n)
for i in range(n):
    e = ico[6 + 16 * i:22 + 16 * i]; size, at = struct.unpack_from('<II', e, 8); b += res(3, i + 1, ico[at:at + size]); group += e[:12] + struct.pack('<H', i + 1)
b += res(14, 1, group) + res(24, 1, open(D + 'setup.manifest', 'rb').read())
def node(key, value=b'', kids=b'', text=False):
    k = key.encode('utf-16-le') + b'\0\0'; h = 6 + len(k); pad = -h % 4; body = b'\0' * pad + value; body += b'\0' * (-(h + len(body)) % 4 if kids else 0) + kids; return struct.pack('<HHH', h + len(body), len(value) // 2 if text else len(value), 1 if text else 0) + k + body
def pads(l): r = b''; 
v = [int(x) for x in (ver + '.0.0.0').split('.')[:4]]; hi, lo = v[0] << 16 | v[1], v[2] << 16 | v[3]; strings = b''
for k, x in (('CompanyName', 'Abzu'), ('FileDescription', title), ('FileVersion', ver), ('InternalName', name), ('LegalCopyright', 'Made by Abzu. Unofficial fan tool'), ('OriginalFilename', name), ('ProductName', 'Mirrorsea Studio'), ('ProductVersion', ver)): s = node(k, (x + '\0').encode('utf-16-le'), text=True); strings += s + b'\0' * (-len(s) % 4)
fixed = struct.pack('<13I', 0xFEEF04BD, 0x10000, hi, lo, hi, lo, 0x3F, 0, 0x40004, 1, 0, 0, 0); a = node('StringFileInfo', kids=node('040904b0', kids=strings, text=True), text=True); a += b'\0' * (-len(a) % 4)
b += res(16, 1, node('VS_VERSION_INFO', fixed, a + node('VarFileInfo', kids=node('Translation', struct.pack('<HH', 0x409, 0x4B0)), text=True)), 0x409)
open(out, 'wb').write(b)
