import fs from 'node:fs/promises';
import { Presentation, PresentationFile } from '@oai/artifact-tool';
const root='D:/Products/Axionora/AxionoraEnv/AxiCore';
const deck=Presentation.create({slideSize:{width:1280,height:720}});
for(let i=1;i<=12;i++){
  const slide=deck.slides.add();
  const path=`${root}/tmp/architecture-deck/qa/slide-${String(i).padStart(2,'0')}.png`;
  const b=await fs.readFile(path);
  const ab=b.buffer.slice(b.byteOffset,b.byteOffset+b.byteLength);
  slide.images.add({blob:ab,contentType:'image/png',alt:`AxiCore architecture slide ${i}`,fit:'fill',position:{left:0,top:0,width:1280,height:720}});
  slide.speakerNotes.textFrame.setText('[Sources]\n- AxiCore repository README.md\n- docs/SOFTWARE_ARCHITECTURE_DOCUMENT.md\n- Current project references, API endpoints, Docker and Azure deployment configuration inspected 2026-08-19');
}
const out=`${root}/output/presentation/AxiCore-Application-Architecture.pptx`;
await fs.mkdir(`${root}/output/presentation`,{recursive:true});
const pptx=await PresentationFile.exportPptx(deck); await pptx.save(out); console.log(out);
