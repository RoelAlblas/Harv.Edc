window.harvLanguage = (() => {
    const supported = value => value && value.toLowerCase().split('-')[0] === 'nl' ? 'nl' : 'en';
    const storageKey = 'harv-language';
    const explicit = value => value === 'en' || value === 'nl' ? value : '';
    let selected;
    let configured = '';
    const saved = () => {
        try { return explicit(localStorage.getItem(storageKey)); } catch { return ''; }
    };
    const get = defaultLanguage => supported(selected || saved() || explicit(defaultLanguage) || navigator.language);
    const apply = language => {
        document.documentElement.lang = language;
        const dutch = language === 'nl';
        document.getElementById('startup-error-text').textContent = dutch ? 'Er is een onverwachte fout opgetreden.' : 'An unhandled error has occurred.';
        document.querySelector('#blazor-error-ui .reload').textContent = dutch ? 'Opnieuw laden' : 'Reload';
        const loading = document.querySelector('[aria-label="Loading application"], [aria-label="Applicatie laden"]');
        if (loading) loading.setAttribute('aria-label', dutch ? 'Applicatie laden' : 'Loading application');
    };
    const set = language => {
        selected = language;
        try {
            if (language === supported(configured || navigator.language)) localStorage.removeItem(storageKey);
            else localStorage.setItem(storageKey, language);
        } catch { /* The current session still uses the selected language. */ }
        document.documentElement.lang = language;
        const errorText = document.getElementById('startup-error-text');
        errorText.textContent = language === 'nl' ? 'Er is een onverwachte fout opgetreden.' : 'An unhandled error has occurred.';
        document.querySelector('#blazor-error-ui .reload').textContent = language === 'nl' ? 'Opnieuw laden' : 'Reload';
    };
    const applyDefault = defaultLanguage => {
        configured = explicit(defaultLanguage);
        selected = undefined;
        const language = get(defaultLanguage);
        apply(language);
        return language;
    };
    const setDefault = defaultLanguage => {
        try { localStorage.removeItem(storageKey); } catch { /* Storage can be disabled. */ }
        return applyDefault(defaultLanguage);
    };
    apply(get());
    return { get, set, applyDefault, setDefault };
})();

window.harvBranding = (() => {
    let style;
    const storageKey = 'harv-theme';
    let light;
    let dark;
    const apply = (faviconUrl, backgroundUrl) => {
        document.getElementById('site-favicon').href = faviconUrl || 'theme/favicon.svg';
        if (style) style.remove();
        style = null;
        if (backgroundUrl) {
            style = document.createElement('style');
            document.head.appendChild(style);
            style.sheet.insertRule('.login-page {}', 0);
            const escaped = backgroundUrl.replace(/\\/g, '\\\\').replace(/"/g, '\\"');
            style.sheet.cssRules[0].style.setProperty('background-image', `url("${escaped}")`, 'important');
        }
    };
    const properties = {
            text: '--theme-text',
            panel: '--theme-panel',
            accent: '--theme-accent',
            surface: '--theme-surface',
            page: '--theme-page'
        };
    const darkProperties = {
            text: '--theme-dark-text',
            panel: '--theme-dark-panel',
            accent: '--theme-dark-accent',
            surface: '--theme-dark-surface',
            page: '--theme-dark-page'
        };
    let mode = (() => {
        try { return localStorage.getItem(storageKey) === 'dark' ? 'dark' : 'light'; } catch { return 'light'; }
    })();
    document.documentElement.dataset.theme = mode;
    const paint = colors => {
        const root = document.documentElement;
        for (const [key, property] of Object.entries(properties)) {
            if (colors[key]) root.style.setProperty(property, colors[key], 'important');
            else root.style.removeProperty(property);
        }
        const probe = document.createElement('span');
        probe.style.display = 'none';
        document.body.appendChild(probe);
        try {
            const color = value => {
                probe.style.color = value;
                const match = getComputedStyle(probe).color.match(/^rgba?\(\s*([\d.]+),\s*([\d.]+),\s*([\d.]+)(?:,\s*([\d.]+))?\s*\)$/);
                if (!match) throw new Error(`Unable to resolve theme color: ${value}`);
                return [Number(match[1]), Number(match[2]), Number(match[3]), match[4] === undefined ? 1 : Number(match[4])];
            };
            const blend = (front, back) => front.slice(0, 3).map((value, index) => value * front[3] + back[index] * (1 - front[3]));
            const luminance = rgb => rgb.map(value => value / 255).map(value => value <= 0.04045 ? value / 12.92 : ((value + 0.055) / 1.055) ** 2.4)
                .reduce((sum, value, index) => sum + value * [0.2126, 0.7152, 0.0722][index], 0);
            const contrast = (foreground, background) => {
                const a = luminance(blend(foreground, background));
                const b = luminance(background);
                return (Math.max(a, b) + 0.05) / (Math.min(a, b) + 0.05);
            };
            const readable = (foreground, background, minimum, preferred) => {
                if (contrast(color(foreground), background) >= minimum) return foreground;
                if (contrast(color(preferred), background) >= minimum) return preferred;
                return ['#17314b', '#ffffff'].reduce((best, candidate) =>
                    contrast(color(candidate), background) > contrast(color(best), background) ? candidate : best);
            };
            const white = [255, 255, 255];
            const page = blend(color('var(--app-background, #e7edf5)'), white);
            const surface = blend(color('var(--theme-surface, #fff)'), page);
            const accent = blend(color('var(--theme-accent, #075c92)'), white);
            const darkText = '#17314b';
            const text = 'var(--theme-text, #17314b)';
            root.style.setProperty('--theme-surface-text', readable(text, surface, 1.25, 'var(--app-text, #17314b)'));
            root.style.setProperty('--theme-page-text', readable(text, page, 1.25, 'var(--app-text, #17314b)'));
            root.style.setProperty('--theme-grid-text', readable(text, surface, 1.25, 'var(--app-text, #17314b)'));
            root.style.setProperty('--theme-page-accent', readable('var(--theme-accent, #075c92)', page, 3, darkText));
            root.style.setProperty('--theme-selection-text', readable('#ffffff', accent, 4.5, darkText));
            root.style.setProperty('--theme-on-accent', readable('#ffffff', accent, 4.5, darkText));
            const accentRgb = accent.slice(0, 3).map(Math.round).join(',');
            root.style.setProperty('--mud-palette-primary-rgb', accentRgb, 'important');
            root.style.setProperty('--mud-palette-secondary-rgb', accentRgb, 'important');
        } finally {
            probe.remove();
        }
    };
    const applyThemeColors = colors => {
        light = colors || {};
        dark = light.dark;
        paint((mode === 'dark' && dark) || light);
    };
    const getThemeMode = () => mode;
    const setThemeMode = value => {
        mode = value === 'dark' ? 'dark' : 'light';
        try {
            if (mode === 'light') localStorage.removeItem(storageKey);
            else localStorage.setItem(storageKey, mode);
        } catch { /* Storage can be disabled. */ }
        document.documentElement.dataset.theme = mode;
        paint((mode === 'dark' && dark) || light || {});
    };
    const getDefaultThemeColors = themeMode => {
        const root = document.documentElement;
        const names = Object.values(themeMode === 'dark' ? darkProperties : properties);
        const overrides = names.map(name => [name, root.style.getPropertyValue(name), root.style.getPropertyPriority(name)]);
        const probe = document.createElement('span');
        try {
            for (const name of names) root.style.removeProperty(name);
            const defaults = getComputedStyle(root);
            probe.style.display = 'none';
            document.body.appendChild(probe);
            return names.map(name => {
                probe.style.color = '';
                probe.style.color = defaults.getPropertyValue(name).trim();
                if (!probe.style.color) throw new Error(`Missing or invalid theme default: ${name}`);
                const match = getComputedStyle(probe).color.match(/^rgb\(\s*(\d+),\s*(\d+),\s*(\d+)\s*\)$/);
                if (!match) throw new Error(`Theme default must be an opaque color: ${name}`);
                return '#' + match.slice(1).map(value => Number(value).toString(16).padStart(2, '0')).join('');
            });
        } finally {
            probe.remove();
            for (const [name, value, priority] of overrides) {
                if (value) root.style.setProperty(name, value, priority);
                else root.style.removeProperty(name);
            }
        }
    };
    return { apply, applyThemeColors, getDefaultThemeColors, getThemeMode, setThemeMode };
})();
