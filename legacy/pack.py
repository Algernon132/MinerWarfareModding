import gzip,struct,sys
from pathlib import Path
root=Path(sys.argv[1])
files=sorted(p for p in root.rglob('*') if p.is_file())
with gzip.open('game.gz','wb',compresslevel=6) as out:
    out.write(struct.pack('<I',len(files)))
    for p in files:
        name=p.relative_to(root).as_posix().encode()
        data=p.read_bytes()
        out.write(struct.pack('<H',len(name))+name+struct.pack('<I',len(data))+data)
print(len(files),'files')
