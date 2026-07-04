// Chart.js interop bridge used by ChartCard.razor.
// Keeps one Chart.js instance per canvas id and re-creates it on every render
// call so Blazor doesn't need to know anything about Chart.js internals.

window.chartsInterop = (function () {
    const instances = new Map();

    const palette = {
        text: '#94A3B8',
        grid: 'rgba(148, 163, 184, 0.10)',
        border: 'rgba(148, 163, 184, 0.18)'
    };

    function baseOptions(showLegend) {
        return {
            responsive: true,
            maintainAspectRatio: false,
            interaction: { mode: 'index', intersect: false },
            plugins: {
                legend: {
                    display: showLegend,
                    position: 'bottom',
                    labels: {
                        color: palette.text,
                        usePointStyle: true,
                        pointStyle: 'circle',
                        boxWidth: 8,
                        boxHeight: 8,
                        padding: 16,
                        font: { family: 'Inter', size: 12 }
                    }
                },
                tooltip: {
                    backgroundColor: '#1E293B',
                    titleColor: '#F8FAFC',
                    bodyColor: '#CBD5E1',
                    borderColor: 'rgba(108, 99, 255, 0.35)',
                    borderWidth: 1,
                    padding: 10,
                    cornerRadius: 10,
                    displayColors: true,
                    boxPadding: 4
                }
            },
            scales: {
                x: {
                    ticks: { color: palette.text, font: { family: 'Inter', size: 11 } },
                    grid: { color: 'transparent' },
                    border: { color: palette.border }
                },
                y: {
                    ticks: { color: palette.text, font: { family: 'Inter', size: 11 } },
                    grid: { color: palette.grid },
                    border: { color: 'transparent' },
                    beginAtZero: true
                }
            }
        };
    }

    function destroy(canvasId) {
        const existing = instances.get(canvasId);
        if (existing) {
            existing.destroy();
            instances.delete(canvasId);
        }
    }

    function render(canvasId, type, labels, datasets, options) {
        const el = document.getElementById(canvasId);
        if (!el) return;

        destroy(canvasId);

        const showLegend = datasets.length > 1 || (options && options.forceLegend);
        const merged = baseOptions(showLegend);

        if (type === 'doughnut' || type === 'pie') {
            delete merged.scales;
        }

        const chart = new Chart(el.getContext('2d'), {
            type: type,
            data: { labels: labels, datasets: datasets },
            options: merged
        });

        instances.set(canvasId, chart);
    }

    return { render, destroy };
})();
