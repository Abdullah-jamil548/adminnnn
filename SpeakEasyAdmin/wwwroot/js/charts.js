// Small Chart.js wrapper so every analytics chart shares the same look.
(function () {
    var palette = ['#217A6C', '#E0A526', '#5B8DEF', '#C2554D', '#8A6FD1', '#57606A', '#2E9687', '#B07D2B'];
    window.sePalette = palette;

    window.seChart = function (id, type, labels, datasets, extra) {
        var el = document.getElementById(id);
        if (!el || typeof Chart === 'undefined') return null;
        Chart.defaults.color = '#5B6B68';
        Chart.defaults.font.family = 'Inter, sans-serif';

        var round = type === 'doughnut' || type === 'pie';
        datasets.forEach(function (d, i) {
            var c = d.color || palette[i % palette.length];
            if (round) {
                d.backgroundColor = d.backgroundColor || labels.map(function (_, j) { return palette[j % palette.length]; });
                d.borderWidth = 0;
            } else if (type === 'line') {
                d.borderColor = d.borderColor || c;
                d.backgroundColor = d.backgroundColor || (datasets.length === 1 ? c + '22' : c);
                d.fill = d.fill !== undefined ? d.fill : datasets.length === 1;
                d.tension = 0.35;
                d.pointRadius = 2;
            } else {
                d.backgroundColor = d.backgroundColor || c;
                d.borderRadius = 6;
            }
        });

        var options = {
            maintainAspectRatio: false,
            plugins: { legend: { display: round || datasets.length > 1, position: 'bottom' } },
            scales: round ? {} : { y: { beginAtZero: true, ticks: { precision: 0 } } }
        };
        if (extra) {
            if (extra.yMax !== undefined) options.scales.y.max = extra.yMax;
            if (extra.stacked) { options.scales.x = { stacked: true }; options.scales.y.stacked = true; }
            if (extra.horizontal) { options.indexAxis = 'y'; options.scales = { x: { beginAtZero: true, max: extra.yMax } }; }
        }
        return new Chart(el, { type: type, data: { labels: labels, datasets: datasets }, options: options });
    };
})();
