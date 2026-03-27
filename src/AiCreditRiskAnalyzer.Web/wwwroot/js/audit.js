/* audit.js — range-slider live bindings + form loader */
(function () {
    'use strict';

    // ── Range → label bindings ───────────────────────────────────────────────
    document.querySelectorAll('[data-bind-value]').forEach(function (el) {
        var targetSel = el.dataset.bindValue;
        var target = document.querySelector(targetSel);
        if (!target) return;

        target.textContent = el.value;
        el.addEventListener('input', function () {
            target.textContent = el.value;
        });
    });

    // ── Loading overlay on audit form submit ─────────────────────────────────
    var form   = document.getElementById('auditForm');
    var loader = document.getElementById('appLoader');
    var btn    = document.getElementById('runAuditBtn');

    if (form && loader) {
        form.addEventListener('submit', function () {
            loader.classList.add('visible');
            if (btn) {
                btn.disabled = true;
                btn.innerHTML = '<span class="spinner-border spinner-border-sm me-2"></span>Analyzing…';
            }
        });
    }

    // ── Bootstrap tooltips ───────────────────────────────────────────────────
    document.querySelectorAll('[data-bs-toggle="tooltip"]').forEach(function (el) {
        new bootstrap.Tooltip(el);
    });
})();
