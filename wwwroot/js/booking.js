// =========================================================
// CineNova - selección de butacas y dulcería (pasos 2 y 3)
// El total mostrado es solo una vista previa: el servidor lo vuelve a calcular.
// =========================================================

(function () {
    const form = document.querySelector('#booking-form');
    if (!form) return;

    const config = form.dataset;
    const seatPrice = Number(config.seatPrice);
    const maxSeats = Number(config.maxSeats);
    const couponCode = config.coupon;
    const couponDiscount = Number(config.discount);

    const selected = new Set();
    const seatsInput = form.querySelector('#selectedSeats');
    const couponInput = form.querySelector('#coupon');
    const buyButton = form.querySelector('#buy');
    const seatsLabel = document.querySelector('#summary-seats');
    const linesList = document.querySelector('#summary-lines');
    const totalLabel = document.querySelector('#summary-total');
    const discountRow = document.querySelector('#summary-discount');
    const quantities = [...document.querySelectorAll('.qty')];

    const money = value => 'C$ ' + value.toLocaleString('es-NI', { minimumFractionDigits: 2, maximumFractionDigits: 2 });

    // Ordena "A2, A10, B1" de forma natural.
    const seatOrder = (a, b) => a[0] === b[0] ? Number(a.slice(1)) - Number(b.slice(1)) : a.localeCompare(b);

    function update() {
        const seats = [...selected].sort(seatOrder);
        seatsInput.value = seats.join(',');
        seatsLabel.textContent = seats.length ? seats.join(', ') : 'Ninguna seleccionada';

        let subtotal = seats.length * seatPrice;
        const lines = [];
        if (seats.length) lines.push([`${seats.length} × Boleto`, seats.length * seatPrice]);

        quantities.forEach(input => {
            const qty = Math.max(0, Math.min(Number(input.max), Number(input.value) || 0));
            if (qty > 0) {
                const amount = qty * Number(input.dataset.price);
                subtotal += amount;
                lines.push([`${qty} × ${input.dataset.name}`, amount]);
            }
        });

        linesList.innerHTML = '';
        lines.forEach(([label, amount]) => {
            const li = document.createElement('li');
            const name = document.createElement('span');
            const value = document.createElement('span');
            name.textContent = label;
            value.textContent = money(amount);
            li.append(name, value);
            linesList.append(li);
        });

        let total = subtotal;
        const hasCoupon = couponInput.value.trim().toUpperCase() === couponCode;
        if (hasCoupon) total = Math.round(subtotal * (1 - couponDiscount) * 100) / 100;
        discountRow.hidden = !hasCoupon;
        discountRow.querySelector('span:last-child').textContent = '− ' + money(subtotal - total);

        totalLabel.textContent = money(total);
        buyButton.disabled = seats.length === 0;
    }

    document.querySelectorAll('.seat:not(.taken)').forEach(button => {
        button.addEventListener('click', () => {
            const seat = button.dataset.seat;
            if (selected.has(seat)) {
                selected.delete(seat);
            } else if (selected.size < maxSeats) {
                selected.add(seat);
            } else {
                alert(`Podés seleccionar hasta ${maxSeats} butacas por compra.`);
                return;
            }
            const active = selected.has(seat);
            button.classList.toggle('active', active);
            button.setAttribute('aria-pressed', active);
            update();
        });
    });

    // Botones − y + de la dulcería.
    document.querySelectorAll('.stepper').forEach(stepper => {
        const input = stepper.querySelector('input');
        stepper.querySelectorAll('button').forEach(button => {
            button.addEventListener('click', () => {
                const next = Number(input.value || 0) + Number(button.dataset.step);
                input.value = Math.max(0, Math.min(Number(input.max), next));
                update();
            });
        });
    });

    quantities.forEach(q => q.addEventListener('input', update));
    couponInput.addEventListener('input', update);
    update();
})();
