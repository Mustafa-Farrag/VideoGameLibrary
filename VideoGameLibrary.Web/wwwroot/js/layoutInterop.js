window.layoutInterop = {
    getItem: (key) => localStorage.getItem(key),
    setItem: (key, value) => localStorage.setItem(key, value),
    prefersDark: () => window.matchMedia('(prefers-color-scheme: dark)').matches,
    setHtmlDark: (isDark) => document.documentElement.classList.toggle('dark', isDark)
};
