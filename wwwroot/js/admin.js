// =========================================================
// CineNova - panel de administración
// Vista previa y verificación de imágenes en los formularios.
//
// Uso en el HTML:
//   <input data-image-url data-preview="#id-del-img">   ← campo de URL
//   <input type="file" data-preview="#id-del-img">      ← campo de archivo
// =========================================================

(function () {
    const GOOGLE_LINK = /^https?:\/\/(www\.)?google\.[^/]+\/(url|search)/i;
    const HOW_TO = 'Abrí la imagen, hacé clic derecho sobre ella y elegí "Copiar dirección de imagen".';

    function showPreview(preview, src) {
        if (!preview) return;
        if (src) {
            preview.src = src;
            preview.hidden = false;
        } else if (preview.dataset.default) {
            preview.src = preview.dataset.default;
        } else {
            preview.hidden = true;
        }
    }

    document.querySelectorAll('input[data-image-url]').forEach(input => {
        const preview = document.querySelector(input.dataset.preview);
        const hint = document.createElement('small');
        hint.className = 'image-hint';
        hint.setAttribute('role', 'status');
        input.after(hint);

        let valid = true;
        let timer;

        function setHint(text, state) {
            hint.textContent = text;
            hint.className = 'image-hint' + (state ? ' ' + state : '');
        }

        function check() {
            const url = input.value.trim();
            if (!url) {
                valid = true;
                setHint('', '');
                showPreview(preview, '');
                return;
            }
            if (GOOGLE_LINK.test(url) && !/\/imgres/i.test(url)) {
                valid = false;
                setHint('✗ Ese es un enlace de búsqueda de Google, no de una imagen. ' + HOW_TO, 'bad');
                showPreview(preview, '');
                return;
            }

            setHint('Comprobando imagen…', '');
            const test = new Image();
            test.onload = () => {
                if (input.value.trim() !== url) return; // el usuario ya cambió el texto
                valid = true;
                setHint(`✓ Imagen válida (${test.naturalWidth} × ${test.naturalHeight} px)`, 'ok');
                showPreview(preview, url);
            };
            test.onerror = () => {
                if (input.value.trim() !== url) return;
                valid = false;
                setHint('✗ Este enlace no muestra una imagen (puede ser una página web). ' + HOW_TO, 'bad');
                showPreview(preview, '');
            };
            test.src = url;
        }

        input.addEventListener('input', () => {
            clearTimeout(timer);
            timer = setTimeout(check, 400);
        });
        input.addEventListener('change', check);

        // Antes de guardar, avisa si alguna imagen no carga.
        input.form?.addEventListener('submit', event => {
            if (!valid && !confirm('Una de las imágenes no carga y no se va a ver en el sitio. ¿Guardar de todos modos?')) {
                event.preventDefault();
            }
        });

        if (input.value.trim()) check();
    });

    // Vista previa inmediata al elegir un archivo.
    document.querySelectorAll('input[type=file][data-preview]').forEach(input => {
        const preview = document.querySelector(input.dataset.preview);
        input.addEventListener('change', () => {
            const file = input.files?.[0];
            if (file && file.type.startsWith('image/')) showPreview(preview, URL.createObjectURL(file));
        });
    });
})();
