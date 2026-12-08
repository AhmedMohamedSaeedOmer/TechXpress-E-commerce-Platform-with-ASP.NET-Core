(function ($) {
    'use strict';

    function token() {
        return $('#antiforgery-form input[name="__RequestVerificationToken"]').val();
    }

    function post(url, data) {
        return $.ajax({
            url: url,
            type: 'POST',
            data: data,
            headers: { 'RequestVerificationToken': token() }
        });
    }

    function toast(message, ok) {
        var $toast = $(
            '<div class="toast align-items-center border-0 text-bg-' + (ok ? 'success' : 'danger') + '" role="alert">' +
            '<div class="d-flex"><div class="toast-body"></div>' +
            '<button type="button" class="btn-close btn-close-white me-2 m-auto" data-bs-dismiss="toast" aria-label="Close"></button>' +
            '</div></div>');

        $toast.find('.toast-body').text(message || '');
        $('#toast-area').append($toast);

        $toast.on('hidden.bs.toast', function () { $toast.remove(); });
        new bootstrap.Toast($toast[0], { delay: 3500 }).show();
    }

    window.TXAdmin = { post: post, toast: toast };

    // Any button with class btn-delete, data-url and data-confirm deletes through AJAX
    // and then reloads the DataTable on the page.
    $(document).on('click', '.btn-delete', function () {
        var $button = $(this);
        if (!confirm($button.data('confirm') || 'Delete this item?')) { return; }

        $button.prop('disabled', true);

        post($button.data('url'))
            .done(function (r) {
                toast(r.message, r.success);
                if (r.success) {
                    $('table.dataTable').DataTable().ajax.reload(null, false);
                } else {
                    $button.prop('disabled', false);
                }
            })
            .fail(function () {
                toast('Something went wrong. Please try again.', false);
                $button.prop('disabled', false);
            });
    });
})(jQuery);


// Back button in the top bar: go to the page we came from, or to the fallback page
// (for example when the admin opened this page directly from a bookmark).
(function ($) {
    'use strict';

    $(document).on('click', '#admin-back', function () {
        var cameFromThisSite = document.referrer && document.referrer.indexOf(window.location.origin) === 0;

        if (window.history.length > 1 && cameFromThisSite) {
            window.history.back();
        } else {
            window.location.href = $(this).data('fallback');
        }
    });
})(jQuery);
