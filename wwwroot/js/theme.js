// =========================================================
// CineNova - modo claro / oscuro
// El tema inicial se aplica en el <head> de cada layout (para que la página
// no "parpadee" en blanco); este archivo solo maneja el botón.
// =========================================================

(function () {
    const root = document.documentElement;

    function labelFor(theme) {
        return theme === 'dark' ? 'Cambiar a modo claro' : 'Cambiar a modo oscuro';
    }

    document.querySelectorAll('[data-theme-toggle]').forEach(button => {
        button.setAttribute('aria-label', labelFor(root.dataset.theme));
        button.title = labelFor(root.dataset.theme);

        button.addEventListener('click', () => {
            const next = root.dataset.theme === 'dark' ? 'light' : 'dark';
            root.dataset.theme = next;
            try { localStorage.setItem('cinenova-theme', next); } catch { /* modo privado: no se guarda */ }

            document.querySelectorAll('[data-theme-toggle]').forEach(b => {
                b.setAttribute('aria-label', labelFor(next));
                b.title = labelFor(next);
            });
        });
    });
})();
