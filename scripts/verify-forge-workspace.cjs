// Local-only browser verification. Credentials are read from the ignored demo-account file.
const { chromium } = require('playwright');
const fs = require('fs');
const path = require('path');
const assert = require('assert/strict');
const web = process.env.FORGE_WEB_URL || 'http://localhost:15242';
const api = process.env.FORGE_API_URL || 'http://localhost:15055';
for (const url of [web, api]) assert(['localhost','127.0.0.1'].includes(new URL(url).hostname));
const email = 'demo.student@axicore.example';
const password = JSON.parse(fs.readFileSync('.local/demo-accounts.json','utf8'))[email];
const screenshots = path.resolve('.local/forge-workspace');
fs.mkdirSync(screenshots, { recursive: true });
(async () => {
  const login = await fetch(api+'/api/auth/login', {method:'POST', headers:{'Content-Type':'application/json'}, body:JSON.stringify({email,password})});
  assert(login.ok, 'Demo API login failed');
  const user = await login.json();
  const headers = {'Authorization':'Bearer '+user.token,'Content-Type':'application/json'};
  const problems = await (await fetch(api+'/api/coding/problems', {headers})).json();
  const problem = problems.find(p => p.title === 'Delivery Total'); assert(problem, 'Foundation problem not found');
  const status = await (await fetch(api+'/api/coding/execution-status', {headers})).json();
  assert.equal(status.configured,false, 'This verification must run with Judge0 disabled');
  const code = '// Browser history verification; execution remains disabled.\nConsole.WriteLine(42);';
  const created = await fetch(api+'/api/coding/submissions', {method:'POST',headers,body:JSON.stringify({problemId:problem.id,language:'csharp',sourceCode:code,useSampleOnly:true,customInput:'42',requestId:crypto.randomUUID()})});
  assert.equal(created.status,202);
  const attempt = await created.json();
  const browser = await chromium.launch({channel:'msedge',headless:true});
  const page = await browser.newPage({viewport:{width:1440,height:1000}});
  const errors=[]; page.on('pageerror',e=>errors.push(e.message));
  async function signIn() {
    await page.getByPlaceholder('student@example.com').fill(email);
    await page.getByPlaceholder('Enter password').fill(password);
    await page.locator('.auth-form button[type=submit]').click();
    await page.locator('.monaco-editor').waitFor({timeout:45000});
  }
  async function enterCode(text) {
    await page.locator('.monaco-editor .view-lines').click({position:{x:100,y:20}});
    await page.keyboard.press('Control+a'); await page.keyboard.insertText(text);
    await page.waitForFunction(text=>Object.keys(localStorage).some(k=>k.startsWith('axiforge:draft:')&&localStorage.getItem(k).includes(text)),text);
  }
  try {
    await page.goto(web+'/login?returnUrl=/practice/'+problem.id);
    await signIn();
    assert(await page.getByRole('button',{name:'Run samples',exact:true}).isDisabled());
    assert.equal(await page.locator('#practice-language').inputValue(),'csharp');
    await enterCode('// persisted C# draft');
    await page.locator('#practice-language').selectOption('python');
    await page.waitForFunction(()=>document.querySelector('.monaco-editor')?.textContent.includes('import'));
    await enterCode('# separate Python draft');
    await page.locator('#practice-language').selectOption('csharp');
    await page.waitForFunction(()=>document.querySelector('.monaco-editor')?.textContent.includes('persisted C# draft'));
    await page.reload();
    await signIn();
    await page.waitForFunction(()=>document.querySelector('.monaco-editor')?.textContent.includes('persisted C# draft'));
    await page.getByRole('button',{name:'Custom input',exact:true}).click();
    await page.locator('#custom-input').fill('[1,2,3]');
    assert(await page.getByRole('button',{name:'Run custom input',exact:true}).isDisabled());
    const handle = page.getByRole('separator');
    await handle.focus(); await page.keyboard.press('ArrowRight');
    assert.equal(await handle.getAttribute('aria-valuenow'),'44');
    await page.getByRole('button',{name:'Submissions',exact:true}).click();
    await page.locator('.history-item').first().click();
    await page.getByText('Submitted code',{exact:true}).click();
    await page.getByText(code,{exact:true}).waitFor();
    page.once('dialog',dialog=>dialog.accept());
    await page.getByRole('button',{name:'Load this code into editor'}).click();
    await page.waitForFunction(()=>document.querySelector('.monaco-editor')?.textContent.includes('Browser history verification'));
    for (const width of [1440,768,390]) {
      await page.setViewportSize({width,height:1000});
      await page.waitForTimeout(300);
      const overflow = await page.evaluate(()=>document.documentElement.scrollWidth>innerWidth+2);
      assert.equal(overflow,false,'Horizontal overflow at '+width);
      await page.screenshot({path:path.join(screenshots,`workspace-${width}.png`),fullPage:true});
    }
    await page.setViewportSize({width:1440,height:1000});
    await page.evaluate(()=>document.documentElement.dataset.theme='dark');
    await page.screenshot({path:path.join(screenshots,'workspace-dark.png'),fullPage:true});
    // Exercise account/problem scoping and unavailable-storage handling through the real editor module.
    const isolated = await page.evaluate(async()=>{
      const m=await import('/editor/editor.js');
      const host=document.createElement('div');host.style.cssText='height:200px;width:600px';document.body.append(host);
      const status=document.createElement('div');document.body.append(status);
      m.create('scope-check',host,status,'different-student','different-problem','csharp','// clean starter',{invokeMethodAsync:()=>Promise.resolve()});
      const clean=m.getValue('scope-check');
      const original=Storage.prototype.setItem;Storage.prototype.setItem=function(){throw new Error('storage blocked');};
      m.getValue('scope-check');const notice=status.textContent;
      Storage.prototype.setItem=original;m.dispose('scope-check');host.remove();status.remove();
      return {clean,notice};
    });
    assert.equal(isolated.clean,'// clean starter');assert.match(isolated.notice,/storage unavailable/);
    assert.deepEqual(errors,[]);
    console.log('PASS: Monaco, drafts, language switching, refresh recovery, history restore, disabled execution, resizing, storage fallback and 3 viewport sizes.');
    console.log('Screenshots: '+screenshots);
  } catch(error) {
    await page.screenshot({path:path.join(screenshots,'failure.png'),fullPage:true});
    console.error(error.message);console.error('Browser errors:',errors);process.exitCode=1;
  } finally { await browser.close(); }
})().catch(e=>{console.error(e.message);process.exitCode=1;});
