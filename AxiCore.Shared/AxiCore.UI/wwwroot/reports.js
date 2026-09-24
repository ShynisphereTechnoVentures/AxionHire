window.axiReports = {
    download(name, contents) {
        const url = URL.createObjectURL(new Blob(['\ufeff', contents], { type: 'text/csv;charset=utf-8' }));
        const a = document.createElement('a');
        a.href = url; a.download = name; a.click();
        setTimeout(() => URL.revokeObjectURL(url), 1000);
    },
    print(title, headers, rows) {
        const frame = document.createElement('iframe');
        frame.style.cssText = 'position:fixed;width:0;height:0;border:0';
        document.body.appendChild(frame);
        const doc = frame.contentDocument;
        doc.title = title;
        const style = doc.createElement('style');
        style.textContent = 'body{font:12px system-ui;color:#111}table{width:100%;border-collapse:collapse}th,td{padding:7px;border:1px solid #bbb;text-align:left}thead{display:table-header-group}tr{break-inside:avoid}h1{font-size:20px}';
        doc.head.appendChild(style);
        const heading = doc.createElement('h1'); heading.textContent = title; doc.body.appendChild(heading);
        const table = doc.createElement('table');
        const head = doc.createElement('thead'); const headerRow = doc.createElement('tr');
        headers.forEach(value => { const th = doc.createElement('th'); th.textContent = value; headerRow.appendChild(th); });
        head.appendChild(headerRow); table.appendChild(head);
        const body = doc.createElement('tbody');
        rows.forEach(values => { const tr = doc.createElement('tr'); values.forEach(value => { const td = doc.createElement('td'); td.textContent = value; tr.appendChild(td); }); body.appendChild(tr); });
        table.appendChild(body); doc.body.appendChild(table);
        frame.contentWindow.addEventListener('afterprint', () => frame.remove(), { once: true });
        frame.contentWindow.focus(); frame.contentWindow.print();
    }
};
