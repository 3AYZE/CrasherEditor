import base64, hashlib, lzma, os, pathlib
root=pathlib.Path(__file__).resolve().parent
data=base64.b64decode(''.join((root/f'part{i:02}.txt').read_text().strip() for i in range(11)),validate=True)
if hashlib.sha256(data).hexdigest()!='023e9edaa012c4df04513eca97f8b2008e5f4b6bff5565de63ea346c7ccc8700':
    raise SystemExit('Source transfer SHA-256 mismatch.')
files=lzma.decompress(data).split(b'\0')
names=['apply_v15.py','CompactUi.cs','DarkUi.cs','PolishUi.cs','prepare_release.py']
if len(files)!=len(names): raise SystemExit('Invalid payload.')
out=pathlib.Path(os.environ['RUNNER_TEMP'])/'cc-v15-patch'
out.mkdir()
for name,content in zip(names,files):
    (out/name).write_bytes(content)
print('Exact V1.5 source patch verified and extracted.')
