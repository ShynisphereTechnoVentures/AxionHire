(() => {
    const root = document.documentElement;
    const choices = ['system', 'light', 'dark'];
    let mode = 'system';
    try { mode = localStorage.getItem('axicore.theme') || mode; } catch { }
    function apply() {
        if (!choices.includes(mode)) mode = 'system';
        if (mode === 'system') delete root.dataset.theme; else root.dataset.theme = mode;
        document.querySelectorAll('[data-axi-theme-toggle]').forEach(button => {
            if (button.textContent !== `Theme: ${mode}`) button.textContent = `Theme: ${mode}`;
            button.setAttribute('aria-label', `Theme: ${mode}. Switch to ${choices[(choices.indexOf(mode) + 1) % choices.length]}`);
        });
    }
    apply();
    document.addEventListener('DOMContentLoaded', apply);
    document.addEventListener('click', event => {
        if (!event.target.closest('[data-axi-theme-toggle]')) return;
        mode = choices[(choices.indexOf(mode) + 1) % choices.length];
        try { localStorage.setItem('axicore.theme', mode); } catch { }
        apply();
    });
    new MutationObserver(apply).observe(document.documentElement, { childList: true, subtree: true });
})();
