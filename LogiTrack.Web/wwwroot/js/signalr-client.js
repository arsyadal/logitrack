// LogiTrack SignalR Client

function showToast(message, type) {
    type = type || 'info';
    var colors = {
        'info':    'bg-brand-600 text-white',
        'primary': 'bg-brand-600 text-white',
        'success': 'bg-emerald-600 text-white',
        'warning': 'bg-amber-500 text-white',
        'danger':  'bg-red-600 text-white',
    };
    var colorClass = colors[type] || colors['info'];
    var el = document.createElement('div');
    el.className = 'flex items-center justify-between gap-3 px-4 py-3 rounded-lg shadow-lg text-sm ' + colorClass;
    el.innerHTML = '<span>' + message + '</span>' +
        '<button onclick="this.parentElement.remove()" class="opacity-70 hover:opacity-100 shrink-0">' +
        '<svg xmlns="http://www.w3.org/2000/svg" class="w-4 h-4" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><line x1="18" y1="6" x2="6" y2="18"/><line x1="6" y1="6" x2="18" y2="18"/></svg>' +
        '</button>';
    var container = document.getElementById('toastContainer');
    if (container) {
        container.appendChild(el);
        setTimeout(function () { if (el.parentElement) el.remove(); }, 5000);
    }
}

var connection = new signalR.HubConnectionBuilder()
    .withUrl('/hubs/shipment')
    .withAutomaticReconnect()
    .build();

connection.on('StatusUpdated', function (data) {
    showToast('Shipment <strong>' + data.shipmentNumber + '</strong> &rarr; <strong>' + data.newStatus + '</strong> by ' + data.changedBy, 'primary');

    // Update badge on detail page if present
    var badge = document.getElementById('currentStatusBadge');
    if (badge) {
        badge.innerHTML = '<span class="inline-flex items-center px-2 py-0.5 rounded text-xs font-medium bg-brand-100 text-brand-700">' + data.newStatus + '</span>';
    }

    // Insert new history row if on same shipment detail
    if (window._shipmentNumber && window._shipmentNumber === data.shipmentNumber) {
        var newRow = '<tr>' +
            '<td class="py-2.5"><span class="inline-flex items-center px-2 py-0.5 rounded text-xs font-medium bg-slate-100 text-slate-600">' + (data.previousStatus || '') + '</span></td>' +
            '<td class="py-2.5"><span class="inline-flex items-center px-2 py-0.5 rounded text-xs font-medium bg-brand-100 text-brand-700">' + data.newStatus + '</span></td>' +
            '<td class="py-2.5 text-xs text-slate-500">' + new Date(data.changedAt).toLocaleString() + '</td>' +
            '<td class="py-2.5 text-xs text-slate-500">' + data.changedBy + '</td>' +
            '<td></td>' +
            '</tr>';
        var histBody = document.getElementById('statusHistoryBody');
        if (histBody) histBody.insertAdjacentHTML('afterbegin', newRow);
    }
});

connection.on('DashboardRefresh', function (data) {
    showToast(data.message, 'success');
});

connection.start().then(function () {
    if (window._isDashboard) {
        connection.invoke('JoinDashboardGroup').catch(console.error);
    }
    if (window._shipmentNumber) {
        connection.invoke('JoinShipmentGroup', window._shipmentNumber).catch(console.error);
    }
}).catch(console.error);
