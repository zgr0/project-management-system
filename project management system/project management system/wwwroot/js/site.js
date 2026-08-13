// Please see documentation at https://learn.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuring this project to bundle and minify static web assets.

function authFetch(url, options = {}) {
    const user = JSON.parse(localStorage.getItem('currentUser') || 'null');
    const headers = { ...(options.headers || {}) };
    if (user?.token) headers['Authorization'] = `Bearer ${user.token}`;
    return fetch(url, { ...options, headers }).then(res => {
        if (res.status === 401) {
            localStorage.removeItem('currentUser');
            window.location.replace('/Home/Auth');
        }
        return res;
    });
}

function fmtFileSize(bytes) {
    if (bytes < 1024) return bytes + ' B';
    if (bytes < 1024 * 1024) return (bytes / 1024).toFixed(1) + ' KB';
    return (bytes / (1024 * 1024)).toFixed(1) + ' MB';
}

/*
 * Wires the Attachments card shared by TaskDetail and ProjectDetail.
 * `basePath` is the parent resource, e.g. `/api/tasks/12` or `/api/projects/3`.
 * Expects these element ids in the page: attachment-count, attachment-alert,
 * attachment-input, attachment-upload-btn, attachments-list.
 */
function createAttachments(basePath) {
    const el = id => document.getElementById(id);
    const currentUser = JSON.parse(localStorage.getItem('currentUser') || 'null');
    const esc = s => String(s).replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;');
    let items = [];
    let limits = null;

    function alertMsg(type, msg) {
        const box = el('attachment-alert');
        box.className = `alert alert-${type}`;
        box.textContent = msg;
        setTimeout(() => box.className = 'alert d-none', 4000);
    }

    // The cap depends on the caller's department, so the hint text has to come from the server.
    async function loadLimits() {
        const hint = el('attachment-hint');
        const res = await authFetch('/api/attachments/limits');
        if (!res.ok) {
            // Better an honest blank than a stale hardcoded list; the server still enforces both rules.
            if (hint) hint.textContent = 'Upload limits unavailable.';
            return;
        }
        limits = await res.json();
        if (hint) {
            const cap = limits.unlimited ? 'No size limit' : `Max ${fmtFileSize(limits.maxSizeBytes)}`;
            hint.textContent = `${cap} • ` + limits.allowedExtensions.map(e => e.replace('.', '')).join(', ');
        }
    }

    async function load() {
        const res = await authFetch(`${basePath}/attachments`);
        if (!res.ok) return;
        items = await res.json();
        el('attachment-count').textContent = items.length;
        const list = el('attachments-list');
        if (!items.length) {
            list.innerHTML = '<div class="text-center text-muted py-2 small">No files attached yet</div>';
            return;
        }
        list.innerHTML = items.map(a => {
            const canDelete = currentUser && (currentUser.id === a.uploadedByUserId || currentUser.role === 'Admin');
            return `
            <div class="d-flex align-items-center gap-2 py-2 border-bottom">
                <span style="flex-shrink:0">📎</span>
                <div class="flex-grow-1 min-width-0">
                    <button type="button" class="btn btn-link p-0 text-start small text-truncate d-block"
                            data-att-action="download" data-att-id="${a.id}">${esc(a.fileName)}</button>
                    <div class="text-muted" style="font-size:.75rem">
                        ${fmtFileSize(a.fileSize)} &bull; ${esc(a.uploadedByUserName)} &bull; ${new Date(a.createdAt).toLocaleString()}
                    </div>
                </div>
                ${canDelete ? `<button type="button" class="btn btn-link btn-sm text-danger p-0" style="font-size:.75rem"
                                       data-att-action="delete" data-att-id="${a.id}">Delete</button>` : ''}
            </div>`;
        }).join('');
    }

    async function upload() {
        if (!currentUser) { alertMsg('danger', 'You must be logged in to upload files.'); return; }
        const input = el('attachment-input');
        const file = input.files && input.files[0];
        if (!file) { alertMsg('warning', 'Choose a file first.'); return; }
        if (limits && !limits.unlimited && file.size > limits.maxSizeBytes) {
            alertMsg('warning', `File exceeds your ${fmtFileSize(limits.maxSizeBytes)} limit.`);
            return;
        }

        const btn = el('attachment-upload-btn');
        btn.disabled = true;
        const form = new FormData();
        form.append('file', file);
        // No Content-Type header — the browser has to set the multipart boundary itself.
        const res = await authFetch(`${basePath}/attachments`, { method: 'POST', body: form });
        btn.disabled = false;

        if (res.ok || res.status === 201) {
            input.value = '';
            load();
        } else {
            const d = await res.json().catch(() => ({}));
            alertMsg(res.status === 403 ? 'danger' : 'warning', d.message || 'Error uploading file.');
        }
    }

    async function download(id) {
        const meta = items.find(a => a.id === id);
        // A plain <a href> cannot carry the JWT, so fetch the bytes and hand the browser a blob.
        const res = await authFetch(`/api/attachments/${id}/download`);
        if (!res.ok) {
            const d = await res.json().catch(() => ({}));
            alertMsg('danger', d.message || 'Error downloading file.');
            return;
        }
        const blob = await res.blob();
        const url = URL.createObjectURL(blob);
        const a = document.createElement('a');
        a.href = url;
        a.download = meta ? meta.fileName : 'download';
        document.body.appendChild(a);
        a.click();
        a.remove();
        URL.revokeObjectURL(url);
    }

    async function remove(id) {
        const meta = items.find(a => a.id === id);
        if (!confirm(`Delete "${meta ? meta.fileName : 'this file'}"? This cannot be undone.`)) return;
        const res = await authFetch(`/api/attachments/${id}`, { method: 'DELETE' });
        if (res.ok) {
            load();
        } else {
            const d = await res.json().catch(() => ({}));
            alertMsg('danger', d.message || 'Error deleting file.');
        }
    }

    el('attachment-upload-btn').addEventListener('click', upload);
    el('attachments-list').addEventListener('click', e => {
        const btn = e.target.closest('[data-att-action]');
        if (!btn) return;
        const id = parseInt(btn.dataset.attId);
        if (btn.dataset.attAction === 'download') download(id);
        else remove(id);
    });

    loadLimits();
    return { load };
}
