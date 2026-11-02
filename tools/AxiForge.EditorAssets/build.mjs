import { build } from 'esbuild';
import { mkdir, copyFile } from 'node:fs/promises';
import { fileURLToPath } from 'node:url';
import path from 'node:path';
const root = path.dirname(fileURLToPath(import.meta.url));
const outdir = path.resolve(root, '../../AxiForge/AxiForge.Web/wwwroot/editor');
await mkdir(outdir, { recursive: true });
await build({ absWorkingDir: root, entryPoints: { editor: 'editor.js', worker: 'node_modules/monaco-editor/esm/vs/editor/editor.worker.js' },
  outdir, bundle: true, splitting: true, format: 'esm', minify: true, loader: { '.ttf': 'file' }, target: 'es2022' });
await copyFile(path.join(root, 'node_modules/monaco-editor/LICENSE'), path.join(outdir, 'MONACO-LICENSE.txt'));
