// Yönetim paneli SignalR istemcisi: canlı istatistikler, anlık etkinlik akışı,
// çevrimiçi yönetici listesi ve yöneticiler arası canlı bildirimler.
window.AdminLive = (function () {
    'use strict';

    if (!window.signalR) {
        return { requestStats: null, sendAnnouncement: null, isConnected: function () { return false; } };
    }

    var badge = document.getElementById('signalrStatusBadge');
    var statusText = document.getElementById('signalrStatusText');
    var onlineCountEl = document.getElementById('onlineAdminCount');
    var onlineListEl = document.getElementById('onlineAdminsList');

    function setState(state, text) {
        if (!badge || !statusText) { return; }
        badge.classList.remove('live-connected', 'live-connecting', 'live-disconnected');
        badge.classList.add('live-' + state);
        statusText.textContent = text;
    }

    function escapeText(value) {
        return value == null ? '' : String(value);
    }

    function formatBytes(bytes) {
        var units = ['B', 'KB', 'MB', 'GB', 'TB'];
        var size = Number(bytes) || 0;
        var unit = 0;
        while (size >= 1024 && unit < units.length - 1) {
            size /= 1024;
            unit++;
        }
        return unit === 0 ? size + ' B' : size.toFixed(1).replace('.', ',') + ' ' + units[unit];
    }

    function flash(el) {
        if (!el) { return; }
        el.classList.remove('live-flash');
        void el.offsetWidth;
        el.classList.add('live-flash');
    }

    function updateText(id, val) {
        var el = document.getElementById(id);
        if (!el) { return; }
        var next = escapeText(val);
        if (el.textContent !== next) {
            el.textContent = next;
            flash(el);
        }
    }

    function applyStats(data) {
        if (!data) { return; }

        updateText('statUsers', data.totalUsers);
        updateText('statActiveUsers', data.activeUsers);
        updateText('statFiles', data.totalFiles);
        updateText('statCategories', data.totalCategories);
        updateText('statRoles', data.totalRoles);
        updateText('statSize', data.totalSize);
        updateText('statToday', data.todayUploads);

        var refreshed = document.getElementById('refreshedAt');
        if (refreshed && data.refreshedAt) {
            refreshed.textContent = data.refreshedAt + ' (SignalR canlı)';
        }

        // Kategori depolama çubuklarını canlı güncelle
        var catHost = document.getElementById('categoryStatsHost');
        if (catHost && Array.isArray(data.categoryStats)) {
            if (data.categoryStats.length === 0) {
                catHost.innerHTML = '<p class="empty-state">Henüz kategori veya dosya yok.</p>';
            } else {
                var ul = document.createElement('ul');
                ul.className = 'stat-list';

                data.categoryStats.forEach(function (c) {
                    var li = document.createElement('li');

                    var row = document.createElement('div');
                    row.className = 'd-flex justify-content-between gap-2';

                    var nameSpan = document.createElement('span');
                    nameSpan.textContent = escapeText(c.name);

                    var metaSpan = document.createElement('span');
                    metaSpan.className = 'text-body-secondary text-nowrap';
                    metaSpan.textContent = (c.fileCount || 0) + ' dosya, ' + formatBytes(c.bytes);

                    row.appendChild(nameSpan);
                    row.appendChild(metaSpan);

                    var usage = document.createElement('div');
                    usage.className = 'usage';
                    var bar = document.createElement('div');
                    bar.className = 'usage-bar';
                    bar.style.width = Math.max(0, Math.min(100, Number(c.percent) || 0)) + '%';
                    usage.appendChild(bar);

                    li.appendChild(row);
                    li.appendChild(usage);
                    ul.appendChild(li);
                });

                catHost.innerHTML = '';
                catHost.appendChild(ul);
            }
        }
    }

    function buildActivityRow(item, includeIp) {
        var tr = document.createElement('tr');
        tr.className = 'live-row-enter';

        var tdTime = document.createElement('td');
        tdTime.className = 'text-nowrap';
        tdTime.textContent = escapeText(includeIp ? item.createdAtFull : item.createdAtShort);

        var tdUser = document.createElement('td');
        tdUser.textContent = escapeText(item.userName);

        var tdAction = document.createElement('td');
        var chip = document.createElement('span');
        chip.className = ('chip ' + escapeText(item.actionCss)).trim();
        chip.textContent = escapeText(item.actionText);
        tdAction.appendChild(chip);

        var tdDetails = document.createElement('td');
        tdDetails.className = 'text-body-secondary';
        tdDetails.textContent = escapeText(item.details || '');

        tr.appendChild(tdTime);
        tr.appendChild(tdUser);
        tr.appendChild(tdAction);
        tr.appendChild(tdDetails);

        if (includeIp) {
            var tdIp = document.createElement('td');
            tdIp.className = 'text-nowrap text-body-secondary';
            tdIp.textContent = escapeText(item.ipAddress || '');
            tr.appendChild(tdIp);
        }

        return tr;
    }

    function applyActivity(item) {
        if (!item) { return; }

        // Dashboard son etkinlikler tablosuna ekle
        var dashBody = document.getElementById('recentActivitiesBody');
        if (dashBody) {
            var emptyDash = document.getElementById('recentActivitiesEmpty');
            var tableWrap = document.getElementById('recentActivitiesWrap');
            if (emptyDash) { emptyDash.classList.add('d-none'); }
            if (tableWrap) { tableWrap.classList.remove('d-none'); }

            dashBody.insertBefore(buildActivityRow(item, false), dashBody.firstChild);
            while (dashBody.rows.length > 10) {
                dashBody.deleteRow(dashBody.rows.length - 1);
            }
        }

        // Etkinlik günlüğü sayfası (filtre yoksa ve 1. sayfadaysa) canlı satır ekle
        var logsBody = document.getElementById('adminLogsBody');
        if (logsBody && logsBody.getAttribute('data-live') === 'true') {
            logsBody.insertBefore(buildActivityRow(item, true), logsBody.firstChild);
            while (logsBody.rows.length > 20) {
                logsBody.deleteRow(logsBody.rows.length - 1);
            }
        }
    }

    function applyOnlineAdmins(data) {
        if (!data) { return; }

        if (onlineCountEl) {
            onlineCountEl.textContent = escapeText(data.count);
        }
        updateText('statOnlineAdmins', data.count);

        if (onlineListEl && Array.isArray(data.admins)) {
            onlineListEl.innerHTML = '';
            if (data.admins.length === 0) {
                var emptyLi = document.createElement('li');
                emptyLi.className = 'px-2 py-1 text-body-secondary';
                emptyLi.textContent = 'Bağlı yönetici yok.';
                onlineListEl.appendChild(emptyLi);
                return;
            }

            data.admins.forEach(function (a) {
                var li = document.createElement('li');
                li.className = 'd-flex align-items-center justify-content-between gap-2 px-2 py-1';

                var nameWrap = document.createElement('div');
                var strong = document.createElement('div');
                strong.className = 'fw-semibold';
                strong.textContent = escapeText(a.fullName);
                var mail = document.createElement('div');
                mail.className = 'text-body-secondary';
                mail.style.fontSize = '0.75rem';
                mail.textContent = escapeText(a.email);
                nameWrap.appendChild(strong);
                nameWrap.appendChild(mail);

                var badgeSpan = document.createElement('span');
                badgeSpan.className = 'chip chip-ok';
                badgeSpan.textContent = (a.connectionCount || 1) + ' sekme';

                li.appendChild(nameWrap);
                li.appendChild(badgeSpan);
                onlineListEl.appendChild(li);
            });
        }
    }

    var connection = new window.signalR.HubConnectionBuilder()
        .withUrl('/hubs/admin')
        .withAutomaticReconnect([0, 2000, 5000, 10000])
        .configureLogging(window.signalR.LogLevel.Warning)
        .build();

    connection.on('ReceiveStats', applyStats);
    connection.on('ReceiveActivity', applyActivity);
    connection.on('ReceiveOnlineAdmins', applyOnlineAdmins);

    connection.on('ReceiveNotification', function (n) {
        if (n && n.message && window.App && window.App.toast) {
            window.App.toast(n.message, n.level === 'warning' ? 'warning' : 'success');
        }
    });

    connection.on('ReceiveAnnouncement', function (a) {
        if (!a || !a.message) { return; }
        var text = '[' + escapeText(a.sentAt) + '] ' + escapeText(a.sender) + ': ' + escapeText(a.message);
        if (window.App && window.App.toast) {
            window.App.toast(text, 'primary');
        }
        var feed = document.getElementById('announcementFeed');
        if (feed) {
            var item = document.createElement('div');
            item.className = 'announcement-item live-row-enter';
            var meta = document.createElement('div');
            meta.className = 'small text-body-secondary';
            meta.textContent = escapeText(a.sender) + ' · ' + escapeText(a.sentAt);
            var body = document.createElement('div');
            body.textContent = escapeText(a.message);
            item.appendChild(meta);
            item.appendChild(body);
            var empty = feed.querySelector('.js-announcement-empty');
            if (empty) { empty.remove(); }
            feed.insertBefore(item, feed.firstChild);
            while (feed.children.length > 5) {
                feed.removeChild(feed.lastChild);
            }
        }
    });

    connection.onreconnecting(function () {
        setState('connecting', 'Yeniden bağlanıyor...');
    });

    connection.onreconnected(function () {
        setState('connected', 'Canlı (SignalR)');
        connection.invoke('RequestStats').catch(function () { });
    });

    connection.onclose(function () {
        setState('disconnected', 'Bağlantı kesildi');
    });

    connection.start()
        .then(function () {
            setState('connected', 'Canlı (SignalR)');
        })
        .catch(function () {
            setState('disconnected', 'Çevrimdışı');
        });

    return {
        isConnected: function () {
            return connection.state === window.signalR.HubConnectionState.Connected;
        },
        requestStats: function () {
            return connection.invoke('RequestStats');
        },
        sendAnnouncement: function (message) {
            return connection.invoke('SendAnnouncement', message);
        },
        applyStats: applyStats
    };
})();
