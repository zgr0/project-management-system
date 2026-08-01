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
