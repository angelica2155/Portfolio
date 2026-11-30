// Drag & drop / file-picker photo uploader with live previews.
(function () {
    var dropzone = document.getElementById('dropzone');
    var input = document.getElementById('imageFiles');
    var grid = document.getElementById('previewGrid');
    var msg = document.getElementById('dropzoneMsg');
    if (!dropzone || !input || !grid) return;

    var MAX_FILES = 10;
    var MAX_BYTES = 10 * 1024 * 1024;
    var TYPES = ['image/jpeg', 'image/png', 'image/gif', 'image/webp'];
    var files = [];

    // Put the chosen files back into the real <input> so the form submits them.
    function sync() {
        var dt = new DataTransfer();
        files.forEach(function (f) { dt.items.add(f); });
        input.files = dt.files;
        render();
    }

    function addFiles(list) {
        var errors = [];
        Array.prototype.forEach.call(list, function (f) {
            if (TYPES.indexOf(f.type) === -1) {
                errors.push(f.name + ' is not a JPG, PNG, GIF or WebP image.');
            } else if (f.size > MAX_BYTES) {
                errors.push(f.name + ' is larger than 10 MB.');
            } else if (files.length >= MAX_FILES) {
                errors.push('Only ' + MAX_FILES + ' photos can be added at a time.');
            } else if (!files.some(function (x) {
                return x.name === f.name && x.size === f.size && x.lastModified === f.lastModified;
            })) {
                files.push(f);
            }
        });
        msg.textContent = errors.filter(function (e, i) { return errors.indexOf(e) === i; }).join(' ');
        sync();
    }

    function render() {
        grid.textContent = '';
        files.forEach(function (f, index) {
            var item = document.createElement('div');
            item.className = 'preview-item';

            var img = document.createElement('img');
            var url = URL.createObjectURL(f);
            img.src = url;
            img.alt = f.name;
            img.onload = function () { URL.revokeObjectURL(url); };

            var remove = document.createElement('button');
            remove.type = 'button';
            remove.className = 'preview-remove';
            remove.setAttribute('aria-label', 'Remove ' + f.name);
            remove.textContent = '\u00D7';
            remove.addEventListener('click', function () {
                files.splice(index, 1);
                msg.textContent = '';
                sync();
            });

            var name = document.createElement('span');
            name.className = 'preview-name';
            name.textContent = f.name;

            item.appendChild(img);
            item.appendChild(remove);
            item.appendChild(name);
            grid.appendChild(item);
        });
    }

    // Open the file manager
    dropzone.addEventListener('click', function () { input.click(); });
    dropzone.addEventListener('keydown', function (e) {
        if (e.key === 'Enter' || e.key === ' ') { e.preventDefault(); input.click(); }
    });
    input.addEventListener('change', function () {
        var picked = Array.prototype.slice.call(input.files);
        addFiles(picked);
    });

    // Drag & drop
    ['dragenter', 'dragover'].forEach(function (t) {
        dropzone.addEventListener(t, function (e) {
            e.preventDefault();
            dropzone.classList.add('is-dragover');
        });
    });
    ['dragleave', 'drop'].forEach(function (t) {
        dropzone.addEventListener(t, function (e) {
            e.preventDefault();
            dropzone.classList.remove('is-dragover');
        });
    });
    dropzone.addEventListener('drop', function (e) {
        if (e.dataTransfer && e.dataTransfer.files) addFiles(e.dataTransfer.files);
    });

    // Dropping a file beside the zone should not navigate away from the form.
    ['dragover', 'drop'].forEach(function (t) {
        window.addEventListener(t, function (e) { e.preventDefault(); });
    });
})();
