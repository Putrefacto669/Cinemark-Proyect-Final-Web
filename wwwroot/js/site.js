// =========================================================
// CineNova - interacciones generales del sitio
// =========================================================

// Menú móvil (botón ☰).
document.querySelectorAll('[data-nav-toggle]').forEach(button => {
    button.addEventListener('click', () => {
        const header = button.closest('.header');
        const open = header.classList.toggle('open');
        button.setAttribute('aria-expanded', open);
    });
});

// Menú desplegable del usuario.
document.querySelectorAll('.user-menu').forEach(menu => {
    const button = menu.querySelector('button');
    button.addEventListener('click', event => {
        event.stopPropagation();
        const open = menu.classList.toggle('open');
        button.setAttribute('aria-expanded', open);
    });
    document.addEventListener('click', () => menu.classList.remove('open'));
});

// Carrusel principal: cambia de película cada 6 segundos.
document.querySelectorAll('[data-slider]').forEach(slider => {
    const slides = [...slider.querySelectorAll('.slide')];
    const dots = [...slider.querySelectorAll('.slider-dots button')];
    if (slides.length < 2) return;

    let current = 0;
    let timer;

    function show(index) {
        current = (index + slides.length) % slides.length;
        slides.forEach((s, i) => s.classList.toggle('active', i === current));
        dots.forEach((d, i) => d.classList.toggle('active', i === current));
    }

    function restart() {
        clearInterval(timer);
        timer = setInterval(() => show(current + 1), 6000);
    }

    dots.forEach((dot, i) => dot.addEventListener('click', () => { show(i); restart(); }));
    slider.querySelector('.prev')?.addEventListener('click', () => { show(current - 1); restart(); });
    slider.querySelector('.next')?.addEventListener('click', () => { show(current + 1); restart(); });
    restart();
});

// Pestañas: los botones con data-tab muestran el panel con el mismo id.
document.querySelectorAll('[data-tabs]').forEach(tabs => {
    const buttons = [...tabs.querySelectorAll('[data-tab]')];
    buttons.forEach(button => {
        button.addEventListener('click', () => {
            buttons.forEach(b => {
                const active = b === button;
                b.classList.toggle('active', active);
                b.setAttribute('aria-selected', active);
                document.getElementById(b.dataset.tab).hidden = !active;
            });
        });
    });
});

// Filtro por categoría (dulcería).
document.querySelectorAll('[data-filter]').forEach(bar => {
    const buttons = [...bar.querySelectorAll('[data-category]')];
    const items = document.querySelectorAll(bar.dataset.filter);
    buttons.forEach(button => {
        button.addEventListener('click', () => {
            buttons.forEach(b => b.classList.toggle('active', b === button));
            const category = button.dataset.category;
            items.forEach(item => {
                item.hidden = category !== 'all' && item.dataset.category !== category;
            });
        });
    });
});
