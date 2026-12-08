// DSMNETWORK — admin dashboard behaviour: confirmation dialogs, slug generation,
// character counters, image picker and checkbox filtering.
(function () {
    'use strict';

    // ------------------------------------------------------------------ Confirmation dialogs
    // Any <form data-confirm="message"> asks for confirmation in a Bootstrap modal before submitting.
    var modalElement = document.getElementById('confirmModal');
    var modal = modalElement && window.bootstrap ? new bootstrap.Modal(modalElement) : null;
    var pendingForm = null;

    document.addEventListener('submit', function (event) {
        var form = event.target;
        if (!form.matches('form[data-confirm]') || form.dataset.confirmed === 'true') return;

        event.preventDefault();
        if (!modal) {
            if (window.confirm(form.dataset.confirm)) { form.dataset.confirmed = 'true'; form.submit(); }
            return;
        }

        pendingForm = form;
        modalElement.querySelector('[data-confirm-message]').textContent = form.dataset.confirm;
        modalElement.querySelector('[data-confirm-accept]').textContent = form.dataset.confirmButton || 'Confirm';
        modal.show();
    });

    if (modalElement) {
        modalElement.querySelector('[data-confirm-accept]').addEventListener('click', function () {
            if (!pendingForm) return;
            pendingForm.dataset.confirmed = 'true';
            modal.hide();
            pendingForm.submit();
        });
    }

    // ------------------------------------------------------------------ Slug generation
    function slugify(value) {
        return value.normalize('NFD').replace(/[̀-ͯ]/g, '')
            .toLowerCase().replace(/[^a-z0-9]+/g, '-').replace(/^-+|-+$/g, '').slice(0, 180);
    }

    var slugSource = document.querySelector('[data-slug-source]');
    var slugTarget = document.querySelector('[data-slug-target]');
    if (slugSource && slugTarget) {
        // Only auto-fill while the slug is empty or still matches the generated value.
        var autoSlug = slugTarget.value === '' || slugTarget.value === slugify(slugSource.value);
        slugSource.addEventListener('input', function () {
            if (autoSlug) slugTarget.value = slugify(slugSource.value);
        });
        slugTarget.addEventListener('input', function () { autoSlug = slugTarget.value === ''; });
        slugTarget.addEventListener('blur', function () { if (slugTarget.value) slugTarget.value = slugify(slugTarget.value); });
    }

    // ------------------------------------------------------------------ Character counters
    document.querySelectorAll('[data-counter]').forEach(function (input) {
        var max = parseInt(input.dataset.counter, 10);
        var counter = document.createElement('span');
        counter.className = 'char-counter';
        input.insertAdjacentElement('afterend', counter);
        var update = function () {
            counter.textContent = input.value.length + ' / ' + max;
            counter.classList.toggle('over', input.value.length > max);
        };
        input.addEventListener('input', update);
        update();
    });

    // ------------------------------------------------------------------ Image field
    document.querySelectorAll('[data-image-field]').forEach(function (field) {
        var preview = field.querySelector('[data-image-preview]');
        var caption = field.querySelector('[data-image-caption]');
        var urlInput = field.querySelector('[data-image-url]');
        var fileInput = field.querySelector('[data-image-file]');
        var removeInput = field.querySelector('[data-image-remove]');
        var fallback = field.dataset.fallback;
        var originalUrl = urlInput.value;

        function markSelected(url) {
            field.querySelectorAll('[data-select-image]').forEach(function (button) {
                button.classList.toggle('selected', button.dataset.selectImage === url);
            });
        }

        fileInput.addEventListener('change', function () {
            var file = fileInput.files && fileInput.files[0];
            if (!file) return;
            if (file.size > 5 * 1024 * 1024) {
                alert('Images must be 5 MB or smaller.');
                fileInput.value = '';
                return;
            }
            var reader = new FileReader();
            reader.onload = function (e) { preview.src = e.target.result; };
            reader.readAsDataURL(file);
            caption.textContent = 'New upload: ' + file.name + ' (saved when you submit the form)';
            removeInput.checked = false;
            markSelected(null);
        });

        field.querySelectorAll('[data-select-image]').forEach(function (button) {
            button.addEventListener('click', function () {
                var url = button.dataset.selectImage;
                urlInput.value = url;
                preview.src = url;
                caption.textContent = url;
                fileInput.value = '';
                removeInput.checked = false;
                markSelected(url);
            });
        });

        removeInput.addEventListener('change', function () {
            if (removeInput.checked) {
                preview.src = fallback;
                caption.textContent = 'The image will be removed when you save.';
                fileInput.value = '';
                markSelected(null);
            } else {
                urlInput.value = originalUrl;
                preview.src = originalUrl || fallback;
                caption.textContent = originalUrl || 'No image selected — a default image will be used.';
                markSelected(originalUrl);
            }
        });
    });

    // ------------------------------------------------------------------ Checkbox picker filter
    document.querySelectorAll('[data-picker]').forEach(function (picker) {
        var filter = picker.querySelector('[data-picker-filter]');
        if (!filter) return;
        filter.addEventListener('input', function () {
            var term = filter.value.trim().toLowerCase();
            picker.querySelectorAll('[data-picker-item]').forEach(function (item) {
                item.hidden = term !== '' && item.textContent.toLowerCase().indexOf(term) === -1;
            });
        });
    });
})();
