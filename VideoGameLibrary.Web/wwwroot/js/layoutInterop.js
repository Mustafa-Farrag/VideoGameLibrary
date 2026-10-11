window.layoutInterop = {
    // Sidebar collapse state still lives in localStorage.
    getItem: (key) => localStorage.getItem(key),
    setItem: (key, value) => localStorage.setItem(key, value),

    // The theme lives in a cookie so the server can read it on every request
    // (static or interactive) and render the dark class into <html> itself.
    setTheme: (isDark) => {
        document.documentElement.classList.toggle('dark', isDark);
        document.cookie = 'theme=' + (isDark ? 'dark' : 'light') + '; path=/; max-age=31536000; samesite=lax';
    },
    toggleTheme: () => {
        window.layoutInterop.setTheme(!document.documentElement.classList.contains('dark'));
    }
};
