// Ortak AJAX ve arayüz yardımcıları. jQuery ve Bootstrap'ten SONRA yüklenir.
window.App = (function ($) {
    'use strict';

    // Her sayfada bulunan antiforgery belirteci (layout'taki @Html.AntiForgeryToken())
    function token() {
        return $('input[name="__RequestVerificationToken"]').first().val();
    }

    // POST isteği. Belirteç başlıkla gönderilir; sunucu [ValidateAntiForgeryToken] ile doğrular.
    function post(url, data) {
        return $.ajax({
            url: url,
            type: 'POST',
            data: data || {},
            dataType: 'json',
            headers: { 'RequestVerificationToken': token() }
        });
    }

    // Sunucunun döndürdüğü { message } varsa onu, yoksa genel bir hata metni verir.
    function errorMessage(xhr) {
        if (xhr && xhr.responseJSON && xhr.responseJSON.message) {
            return xhr.responseJSON.message;
        }
        if (xhr && (xhr.status === 401 || xhr.status === 403)) {
            return 'Bu işlem için yetkiniz yok ya da oturumunuz sona erdi.';
        }
        return 'İşlem sırasında bir hata oluştu. Lütfen tekrar deneyin.';
    }

    // Sağ altta kısa süreli bildirim gösterir. type: 'success' | 'danger' | 'warning' | 'primary'
    function toast(message, type) {
        var host = document.getElementById('toastHost');
        if (!host || !window.bootstrap) { window.alert(message); return; }

        var el = document.createElement('div');
        el.className = 'toast align-items-center border-0 text-bg-' + (type || 'success');
        el.setAttribute('role', type === 'danger' ? 'alert' : 'status');
        el.innerHTML = '<div class="d-flex"><div class="toast-body"></div>' +
            '<button type="button" class="btn-close btn-close-white me-2 m-auto" data-bs-dismiss="toast" aria-label="Kapat"></button></div>';
        el.querySelector('.toast-body').textContent = message;   // textContent: HTML enjekte edilemez

        host.appendChild(el);
        el.addEventListener('hidden.bs.toast', function () { el.remove(); });
        new window.bootstrap.Toast(el, { delay: 5000 }).show();
    }

    function formatSize(bytes) {
        var units = ['B', 'KB', 'MB', 'GB'];
        var size = Number(bytes) || 0;
        var unit = 0;
        while (size >= 1024 && unit < units.length - 1) {
            size /= 1024;
            unit++;
        }
        return unit === 0 ? size + ' B' : size.toFixed(1).replace('.', ',') + ' ' + units[unit];
    }

    // Sayfa içi dosya önizleme penceresi (resim, PDF, düz metin)
    function openPreview(options) {
        var modalEl = document.getElementById('filePreviewModal');
        if (!modalEl || !window.bootstrap) {
            window.open(options.previewUrl, '_blank', 'noopener');
            return;
        }

        var titleEl = document.getElementById('previewModalTitle');
        var stageEl = document.getElementById('previewModalStage');
        var openTabEl = document.getElementById('previewOpenTab');
        var downloadEl = document.getElementById('previewDownload');

        titleEl.textContent = options.name || 'Önizleme';
        openTabEl.setAttribute('href', options.previewUrl);

        if (options.downloadUrl) {
            downloadEl.setAttribute('href', options.downloadUrl);
            downloadEl.classList.remove('d-none');
        } else {
            downloadEl.classList.add('d-none');
        }

        stageEl.innerHTML = '';
        var type = (options.contentType || '').toLowerCase();

        if (type.indexOf('image/') === 0) {
            var img = document.createElement('img');
            img.src = options.previewUrl;
            img.alt = options.name || 'Önizleme';
            stageEl.appendChild(img);
        } else {
            var frame = document.createElement('iframe');
            frame.src = options.previewUrl;
            frame.title = options.name || 'Dosya önizleme';
            stageEl.appendChild(frame);
        }

        modalEl.addEventListener('hidden.bs.modal', function cleanup() {
            stageEl.innerHTML = '';
            modalEl.removeEventListener('hidden.bs.modal', cleanup);
        });

        window.bootstrap.Modal.getOrCreateInstance(modalEl).show();
    }

    // Şifre görünürlüğü düğmesi (.js-toggle-password)
    $(document).on('click', '.js-toggle-password', function () {
        var $btn = $(this);
        var $input = $btn.closest('.input-group').find('input');
        var isPwd = $input.attr('type') === 'password';
        $input.attr('type', isPwd ? 'text' : 'password');
        $btn.find('i').toggleClass('bi-eye', !isPwd).toggleClass('bi-eye-slash', isPwd);
        $btn.attr('aria-label', isPwd ? 'Şifreyi gizle' : 'Şifreyi göster');
    });

    // Global önizleme tetikleyicisi (.js-preview-file)
    $(document).on('click', '.js-preview-file', function (e) {
        e.preventDefault();
        var $el = $(this);
        openPreview({
            name: $el.attr('data-name'),
            contentType: $el.attr('data-type'),
            previewUrl: $el.attr('data-preview-url') || $el.attr('href'),
            downloadUrl: $el.attr('data-download-url')
        });
    });

    return {
        post: post,
        toast: toast,
        errorMessage: errorMessage,
        formatSize: formatSize,
        openPreview: openPreview
    };
})(jQuery);
