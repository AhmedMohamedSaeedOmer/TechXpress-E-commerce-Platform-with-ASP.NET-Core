(function ($) {
    'use strict';

    // ---------- helpers ----------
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

    function money(value) {
        return Number(value).toLocaleString('en-US', {
            minimumFractionDigits: 2,
            maximumFractionDigits: 2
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
        new bootstrap.Toast($toast[0], { delay: 3000 }).show();
    }

    function setCartCount(count) {
        $('#cart-count').text(count).toggleClass('d-none', !(count > 0));
    }

    function onAjaxError(xhr) {
        if (xhr.status === 400) {
            toast('The request was rejected. Please refresh the page and try again.', false);
        } else {
            toast('Something went wrong. Please try again.', false);
        }
    }

    // ---------- add to cart ----------
    // Replies look like { success, message, data: { cartCount } }
    $(document).on('click', '.btn-add-to-cart', function () {
        var $button = $(this);
        $button.prop('disabled', true);

        post('/Cart/Add', { productId: $button.data('product-id'), quantity: 1 })
            .done(function (r) {
                toast(r.message, r.success);
                if (r.success && r.data) { setCartCount(r.data.cartCount); }
            })
            .fail(onAjaxError)
            .always(function () { $button.prop('disabled', false); });
    });

    // ---------- cart page ----------
    function updateSummary(data) {
        $('#sum-subtotal').text(money(data.subtotal));
        $('#sum-discount').text(money(data.discount));
        $('#sum-total').text(money(data.total));
        $('#discount-row').toggleClass('d-none', !(data.discount > 0));
        setCartCount(data.cartCount);
    }

    $(document).on('change', '.cart-qty', function () {
        var $input = $(this);
        var $row = $input.closest('tr');
        var quantity = parseInt($input.val(), 10);

        if (isNaN(quantity)) { quantity = 1; $input.val(1); }

        post('/Cart/Update', { productId: $input.data('product-id'), quantity: quantity })
            .done(function (r) {
                if (!r.success) {
                    toast(r.message, false);
                    setTimeout(function () { location.reload(); }, 1200);
                    return;
                }
                if (r.data.cartCount === 0) { location.reload(); return; }
                if (quantity <= 0) { $row.remove(); }
                $row.find('.line-total').text(money(r.data.lineTotal));
                updateSummary(r.data);
            })
            .fail(onAjaxError);
    });

    $(document).on('click', '.btn-remove', function () {
        var $button = $(this);

        post('/Cart/Remove', { productId: $button.data('product-id') })
            .done(function (r) {
                if (r.data.cartCount === 0) { location.reload(); return; }
                $button.closest('tr').remove();
                updateSummary(r.data);
            })
            .fail(onAjaxError);
    });

    // ---------- live search ----------
    // Reply looks like { success, data: [ { id, name, price, imageUrl, stockQuantity } ] }
    var searchTimer = null;
    var $results = $('#live-search-results');

    $('#live-search').on('input', function () {
        var term = $.trim($(this).val());
        clearTimeout(searchTimer);

        if (term.length < 2) {
            $results.empty().addClass('d-none');
            return;
        }

        searchTimer = setTimeout(function () {
            $.getJSON('/Products/Search', { search: term })
                .done(function (r) {
                    var items = (r && r.data) || [];
                    $results.empty();

                    if (!items.length) {
                        $results.append($('<div class="list-group-item text-muted">').text('No products found'));
                    }

                    $.each(items, function (_, p) {
                        var $link = $('<a class="list-group-item list-group-item-action d-flex justify-content-between">')
                            .attr('href', '/Products/Details/' + p.id);
                        $link.append($('<span>').text(p.name));
                        $link.append($('<span class="text-muted ms-3">').text(money(p.price)));
                        $results.append($link);
                    });

                    $results.removeClass('d-none');
                });
        }, 300);
    });

    $(document).on('click', function (e) {
        if (!$(e.target).closest('#live-search, #live-search-results').length) {
            $results.addClass('d-none');
        }
    });
})(jQuery);
