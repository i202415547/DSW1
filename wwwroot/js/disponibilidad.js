/* Disponibilidad por cancha y fecha (fetch + JSON) y mapa semanal.
   Los datos vienen de DisponibilidadController (Horas / Semana) y las horas se
   agregan al carrito con CarritoController.Agregar (POST JSON con token antiforgery). */
(function () {
    'use strict';
    const cfg = window.TL || {};
    const $ = (id) => document.getElementById(id);
    const selCancha = $('selCancha');
    const txtFecha = $('txtFecha');
    const grid = $('gridHoras');
    const mapa = $('mapaSemana');
    const aviso = $('avisoDisp');
    const badge = $('badgeCarrito');
    if (!selCancha || !txtFecha) return;

    const token = () => (document.querySelector('input[name="__RequestVerificationToken"]') || {}).value || '';
    const money = (n) => 'S/ ' + Number(n).toFixed(2);

    function mostrarAviso(texto, tipo) {
        aviso.className = 'alert alert-' + tipo;
        aviso.textContent = texto;
        clearTimeout(mostrarAviso._t);
        mostrarAviso._t = setTimeout(() => aviso.classList.add('d-none'), 4500);
    }

    async function pedirJson(url) {
        const r = await fetch(url, { headers: { 'Accept': 'application/json' } });
        const datos = await r.json().catch(() => ({}));
        if (!r.ok) throw new Error(datos.mensaje || 'No se pudo obtener la información.');
        return datos;
    }

    function textoEstado(h) {
        if (h.estado === 'libre') return money(h.precio) + (h.noche ? ' · noche' : '');
        if (h.estado === 'ocupada') return 'Ocupada';
        if (h.estado === 'carrito') return 'En su carrito';
        if (h.estado === 'retenida') return 'Otro usuario está por confirmar';
        return 'Ya pasó';
    }

    function dibujarHoras(d) {
        grid.innerHTML = '';
        $('tituloHoras').textContent = d.cancha.nombre + ' · ' + d.fecha.split('-').reverse().join('/');
        d.horas.forEach((h) => {
            const col = document.createElement('div');
            col.className = 'col-6 col-md-4 col-xl-3';
            const btn = document.createElement('button');
            btn.type = 'button';
            btn.className = 'slot slot-' + h.estado;
            btn.innerHTML = '<span class="slot-hora">' + h.rango + '</span><span class="slot-info">' + textoEstado(h) + '</span>';
            const clicable = h.estado === 'libre' && cfg.puedeReservar;
            btn.disabled = !clicable;
            if (clicable) btn.addEventListener('click', () => agregar(h.hora));
            col.appendChild(btn);
            grid.appendChild(col);
        });
    }

    async function cargarHoras() {
        if (!selCancha.value || !txtFecha.value) return;
        grid.innerHTML = '<div class="col-12 text-muted">Cargando…</div>';
        try {
            const d = await pedirJson(cfg.urlHoras + '?idCancha=' + encodeURIComponent(selCancha.value) + '&fecha=' + encodeURIComponent(txtFecha.value));
            dibujarHoras(d);
        } catch (e) {
            grid.innerHTML = '';
            mostrarAviso(e.message, 'danger');
        }
    }

    function dibujarSemana(d) {
        let html = '<table class="table table-bordered table-sm text-center mapa"><thead><tr><th></th>';
        d.dias.forEach((x) => { html += '<th class="mapa-dia" data-fecha="' + x.fecha + '" role="button">' + x.etiqueta + '</th>'; });
        html += '</tr></thead><tbody>';
        d.filas.forEach((f) => {
            html += '<tr><th class="text-muted fw-normal">' + f.rango + '</th>';
            f.celdas.forEach((estado, i) => {
                html += '<td class="celda celda-' + estado + '" data-fecha="' + d.dias[i].fecha + '" title="' + estado + '"></td>';
            });
            html += '</tr>';
        });
        html += '</tbody></table>';
        mapa.innerHTML = html;
        mapa.querySelectorAll('[data-fecha]').forEach((el) => {
            el.addEventListener('click', () => { txtFecha.value = el.getAttribute('data-fecha'); cargarHoras(); window.scrollTo({ top: 0, behavior: 'smooth' }); });
        });
    }

    async function cargarSemana() {
        if (!selCancha.value || !txtFecha.value) return;
        try {
            const d = await pedirJson(cfg.urlSemana + '?idCancha=' + encodeURIComponent(selCancha.value) + '&inicio=' + encodeURIComponent(txtFecha.value));
            dibujarSemana(d);
        } catch (e) {
            mapa.innerHTML = '';
        }
    }

    function recargarTodo() { cargarHoras(); cargarSemana(); }

    async function agregar(hora) {
        try {
            const r = await fetch(cfg.urlAgregar, {
                method: 'POST',
                headers: { 'Content-Type': 'application/json', 'RequestVerificationToken': token() },
                body: JSON.stringify({ idCancha: parseInt(selCancha.value, 10), fecha: txtFecha.value, hora: hora })
            });
            const d = await r.json().catch(() => ({}));
            if (!r.ok || !d.ok) throw new Error(d.mensaje || 'No se pudo agregar la hora.');
            if (badge) badge.textContent = d.cantidad;
            mostrarAviso(d.mensaje + ' Total del carrito: ' + money(d.total), 'success');
        } catch (e) {
            mostrarAviso(e.message, 'warning');
        }
        recargarTodo();
    }

    selCancha.addEventListener('change', recargarTodo);
    txtFecha.addEventListener('change', recargarTodo);
    recargarTodo();

    if (window.signalR && cfg.urlHub) {
        const hub = new signalR.HubConnectionBuilder()
            .withUrl(cfg.urlHub)
            .withAutomaticReconnect()
            .build();

        hub.on('DisponibilidadActualizada', (payload) => {
            if (!payload || !payload.idCancha || Number(selCancha.value) === payload.idCancha) {
                recargarTodo();
            }
        });

        hub.start().catch(() => { });
    }
})();
