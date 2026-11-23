(function () {
    const config = document.getElementById('idle-config');
    if (!config) return; // not signed in

    const timeoutMs = Number(config.dataset.timeoutMinutes) * 60 * 1000;
    const warningMs = timeoutMs - Number(config.dataset.warningMinutes) * 60 * 1000;
    const keepAliveUrl = config.dataset.keepaliveUrl;
    const pingEveryMs = 60 * 1000; // tell the server we're active at most once a minute

    const modal = new bootstrap.Modal(document.getElementById('idleModal'),
        { backdrop: 'static', keyboard: false });
    const countdown = document.getElementById('idle-countdown');
    const logoutForm = document.getElementById('idle-logout-form');
    const logoutReason = document.getElementById('idle-logout-reason');

    let lastActivity = Date.now();
    let lastPing = Date.now();
    let warningShown = false;
    let loggingOut = false;

    // Keep the server session alive while the user is active
    function ping() {
        lastPing = Date.now();
        fetch(keepAliveUrl, { credentials: 'same-origin', cache: 'no-store' })
            .then(r => {
                // If the server session already ended, we get redirected to Login
                if (r.redirected || !r.ok) window.location.reload();
            })
            .catch(() => { /* network blip — ignore */ });
    }

    function onActivity() {
        if (warningShown || loggingOut) return; // once warned, only the button counts
        lastActivity = Date.now();
        if (Date.now() - lastPing > pingEveryMs) ping();
    }

    function logout(reason) {
        if (loggingOut) return;
        loggingOut = true;
        logoutReason.value = reason;
        logoutForm.submit();
    }

    ['mousemove', 'mousedown', 'keydown', 'scroll', 'touchstart'].forEach(evt =>
        document.addEventListener(evt, onActivity, { passive: true }));

    document.getElementById('idle-stay').addEventListener('click', () => {
        warningShown = false;
        modal.hide();
        lastActivity = Date.now();
        ping();
    });

    document.getElementById('idle-logout-now').addEventListener('click', () => logout(''));

    // Check once per second
    setInterval(() => {
        if (loggingOut) return;
        const idle = Date.now() - lastActivity;

        if (idle >= timeoutMs) {
            logout('timeout');
            return;
        }

        if (idle >= warningMs) {
            if (!warningShown) {
                warningShown = true;
                modal.show();
            }
            const secondsLeft = Math.ceil((timeoutMs - idle) / 1000);
            const m = Math.floor(secondsLeft / 60);
            const s = String(secondsLeft % 60).padStart(2, '0');
            countdown.textContent = `${m}:${s}`;
        }
    }, 1000);
})();