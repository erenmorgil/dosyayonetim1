// Ortak AJAX yardımcıları. jQuery ve Bootstrap'ten SONRA yüklenir.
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

    // Sağ üstte kısa süreli bildirim gösterir. type: 'success' | 'danger'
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

    return { post: post, toast: toast, errorMessage: errorMessage };
})(jQuery);
