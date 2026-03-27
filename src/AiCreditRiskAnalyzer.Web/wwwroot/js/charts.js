/* charts.js — renders Gauge + Feature Impact charts on the Result page */
(function () {
    'use strict';

    var data = window.auditData;
    if (!data) return;

    var prob      = Math.round(data.probability * 1000) / 10;   // 0-100 %
    var isApproved = data.decision === 'APPROVED';
    var mainColor  = isApproved ? '#4caf50' : '#ef5350';

    // ── Shared chart defaults ────────────────────────────────────────────────
    Chart.defaults.color = 'rgba(255,255,255,0.5)';
    Chart.defaults.font.family = 'Inter, system-ui, sans-serif';
    Chart.defaults.font.size   = 12;

    // ── Helper: doughnut gauge ────────────────────────────────────────────────
    function buildGauge(canvasId) {
        var ctx = document.getElementById(canvasId);
        if (!ctx) return;
        return new Chart(ctx, {
            type: 'doughnut',
            data: {
                datasets: [{
                    data: [prob, 100 - prob],
                    backgroundColor: [mainColor, 'rgba(255,255,255,0.06)'],
                    borderWidth: 0,
                    borderRadius: 4
                }]
            },
            options: {
                cutout: '78%',
                rotation: -90, circumference: 180,
                responsive: true,
                plugins: { legend: { display: false }, tooltip: { enabled: false } }
            }
        });
    }

    buildGauge('probGauge');
    buildGauge('probGaugeWide');

    // ── Feature Impact bar chart ─────────────────────────────────────────────
    var impactCtx = document.getElementById('impactChart');
    if (impactCtx && data.impacts && data.impacts.length) {
        var labels  = data.impacts.map(function (i) { return i.parameter; });
        var weights = data.impacts.map(function (i) { return Math.round(i.riskWeight * 100); });

        var colors = weights.map(function (w) {
            if (w >= 75) return 'rgba(239,83,80,0.75)';
            if (w >= 50) return 'rgba(255,179,0,0.75)';
            return 'rgba(76,175,80,0.75)';
        });

        new Chart(impactCtx, {
            type: 'bar',
            data: {
                labels: labels,
                datasets: [{
                    label: 'Risk Weight (%)',
                    data: weights,
                    backgroundColor: colors,
                    borderRadius: 5,
                    borderSkipped: false
                }]
            },
            options: {
                indexAxis: 'y',
                responsive: true,
                plugins: {
                    legend: { display: false },
                    tooltip: {
                        callbacks: {
                            label: function (ctx) { return ' ' + ctx.parsed.x + '%'; }
                        }
                    }
                },
                scales: {
                    x: {
                        min: 0, max: 100,
                        grid: { color: 'rgba(255,255,255,0.05)' },
                        ticks: { callback: function (v) { return v + '%'; } }
                    },
                    y: { grid: { display: false } }
                }
            }
        });
    }
})();
