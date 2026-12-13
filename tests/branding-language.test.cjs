const { test } = require('node:test');
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const vm = require('node:vm');

const source = fs.readFileSync(path.join(__dirname, '..', 'src', 'Harv.Edc.Clients.Blazor', 'wwwroot', 'language.js'), 'utf8');

function initialize(saved, browserLanguage = 'en-US') {
    const values = new Map(saved ? [['harv-language', saved]] : []);
    const favicon = {};
    const error = {};
    const reload = {};
    const styles = [];
    const document = {
        documentElement: {},
        getElementById: id => id === 'site-favicon' ? favicon : error,
        querySelector: selector => selector.startsWith('#blazor-error-ui') ? reload : null,
        head: { appendChild: style => styles.push(style) },
        createElement: () => ({
            removed: false,
            remove() { this.removed = true; },
            sheet: {
                cssRules: [],
                insertRule() { this.cssRules.push({ style: { setProperty(name, value, priority) { Object.assign(this, { name, value, priority }); } } }); }
            }
        })
    };
    const context = {
        window: {}, document,
        navigator: { language: browserLanguage },
        localStorage: { getItem: key => values.get(key), setItem: (key, value) => values.set(key, value), removeItem: key => values.delete(key) }
    };
    vm.runInNewContext(source, context);
    return { ...context, favicon, styles, values };
}

test('a saved choice survives reload and wins over the administrator default', () => {
    const returning = initialize('nl');
    assert.equal(returning.window.harvLanguage.applyDefault('en'), 'nl');
    assert.equal(returning.document.documentElement.lang, 'nl');
    assert.equal(initialize(null).window.harvLanguage.applyDefault('nl'), 'nl');
    assert.equal(initialize(null).window.harvLanguage.applyDefault('en'), 'en');
});

test('browser default uses the saved choice, then browser fallback', () => {
    assert.equal(initialize('nl').window.harvLanguage.applyDefault(''), 'nl');
    assert.equal(initialize(null, 'nl-NL').window.harvLanguage.applyDefault(''), 'nl');
    assert.equal(initialize(null, 'fr-FR').window.harvLanguage.applyDefault(''), 'en');
});

test('only a choice that differs from the default is stored', () => {
    const visitor = initialize(null, 'nl-NL');
    visitor.window.harvLanguage.applyDefault('en');
    visitor.window.harvLanguage.set('nl');
    assert.equal(visitor.values.get('harv-language'), 'nl');
    assert.equal(visitor.window.harvLanguage.get(), 'nl');
    visitor.window.harvLanguage.set('en');
    assert.equal(visitor.values.has('harv-language'), false);
});

test('choosing the browser language stores nothing', () => {
    const visitor = initialize(null, 'nl-NL');
    visitor.window.harvLanguage.applyDefault('');
    visitor.window.harvLanguage.set('en');
    assert.equal(visitor.values.get('harv-language'), 'en');
    visitor.window.harvLanguage.set('nl');
    assert.equal(visitor.values.has('harv-language'), false);
});

test('setDefault clears the stored choice and applies the new default', () => {
    const administrator = initialize('nl');
    assert.equal(administrator.window.harvLanguage.setDefault('en'), 'en');
    assert.equal(administrator.values.has('harv-language'), false);
    assert.equal(administrator.document.documentElement.lang, 'en');
});

test('branding applies and clears both image overrides', () => {
    const page = initialize();
    page.window.harvBranding.apply('https://example.test/icon.png', 'https://example.test/bg.jpg');
    assert.equal(page.favicon.href, 'https://example.test/icon.png');
    const image = page.styles[0].sheet.cssRules[0].style;
    assert.equal(image.name, 'background-image');
    assert.equal(image.value, 'url("https://example.test/bg.jpg")');
    assert.equal(image.priority, 'important');
    page.window.harvBranding.apply('', '');
    assert.equal(page.favicon.href, 'theme/favicon.svg');
    assert.equal(page.styles[0].removed, true);
});

test('theme reset retains stylesheet defaults and chooses readable page and selection colors', () => {
    const css = fs.readFileSync(path.join(__dirname, '..', 'src', 'Harv.Edc.Clients.Blazor', 'wwwroot', 'theme', 'theme.css'), 'utf8');
    const defaults = new Map([...css.matchAll(/(--theme-[\w-]+):\s*([^;]+);/g)].map(match => [match[1], match[2].trim()]));
    const values = new Map();
    const priorities = new Map();
    const root = { style: {
        setProperty: (name, value, priority) => { values.set(name, value); priorities.set(name, priority || ''); },
        removeProperty: name => { values.delete(name); priorities.delete(name); },
        getPropertyValue: name => values.get(name) || '',
        getPropertyPriority: name => priorities.get(name) || ''
    } };
    const resolve = value => {
        const variable = /^var\((--[\w-]+),\s*(.*)\)$/.exec(value);
        return variable ? resolve(values.get(variable[1]) || defaults.get(variable[1]) || variable[2]) : value;
    };
    const getComputedStyle = element => element === root
        ? { getPropertyValue: name => values.get(name) || defaults.get(name) || '' }
        : { color: (() => {
            const value = resolve(element.style.color);
            if (value.startsWith('rgb')) return value;
            const hex = value.slice(1);
            const expanded = hex.length === 3 ? [...hex].map(char => char + char).join('') : hex;
            const parts = [0, 2, 4].map(index => parseInt(expanded.slice(index, index + 2), 16));
            return `rgb(${parts.join(', ')})`;
        })() };
    const document = {
        documentElement: root,
        getElementById: () => ({}),
        querySelector: selector => selector.startsWith('#blazor-error-ui') ? {} : null,
        body: { appendChild() {} },
        createElement: () => ({ style: {}, remove() {} })
    };
    const context = { window: {}, document, getComputedStyle, navigator: { language: 'en' }, localStorage: { getItem: () => null } };
    vm.runInNewContext(source, context);
    const branding = context.window.harvBranding;
    branding.applyThemeColors({ text: '#ff0000', panel: '#123456', selectionBackground: '#000000' });
    assert.equal(values.get('--theme-page-text'), 'var(--app-text, #17314b)');
    assert.equal(values.get('--theme-grid-text'), 'var(--theme-text, #17314b)');
    assert.equal(values.get('--theme-selection-text'), 'var(--app-primary-text, #fff)');
    const restored = branding.getDefaultThemeColors();
    assert.equal(restored[0], '#f4f8ff');
    assert.equal(restored[1], '#10243d');
    assert.equal(restored[11], '#24588b');
    assert.equal(restored[12], '#0b1c32');
    assert.equal(values.get('--theme-text'), '#ff0000');
    const keys = ['text', 'panel', 'companyName', 'inputBorder', 'inputBackground', 'inputText', 'accent', 'buttonBackground', 'buttonText', 'focus', 'loadingTrack', 'selectionBackground'];
    branding.applyThemeColors(Object.fromEntries(keys.map((key, index) => [key, restored[index]])));
    assert.equal(values.get('--theme-text'), '#f4f8ff');
    assert.equal(values.get('--theme-page-text'), 'var(--app-text, #17314b)');
    assert.equal(values.get('--theme-grid-text'), 'var(--app-text, #17314b)');
    assert.equal(values.get('--theme-page-accent'), 'var(--theme-button-background, #075c92)');
    assert.equal(values.get('--theme-selection-text'), 'var(--app-primary-text, #fff)');
    values.set('--app-background', '#123456');
    branding.applyThemeColors({ text: '#ffffff' });
    assert.equal(values.get('--theme-page-text'), 'var(--theme-text, #17314b)');
    assert.equal(values.get('--theme-grid-text'), 'var(--app-text, #17314b)');
    values.set('--mud-palette-surface', '#000000');
    branding.applyThemeColors({ text: '#ffffff' });
    assert.equal(values.get('--theme-grid-text'), 'var(--theme-text, #17314b)');
});

test('default palette maintains contrast for text and controls', () => {
    const css = fs.readFileSync(path.join(__dirname, '..', 'src', 'Harv.Edc.Clients.Blazor', 'wwwroot', 'theme', 'theme.css'), 'utf8');
    const colors = new Map([...css.matchAll(/(--theme-[\w-]+):\s*(#[\da-f]{6});/gi)].map(match => [match[1], match[2]]));
    const luminance = name => {
        const color = colors.get(name);
        assert.ok(color, `Missing color ${name}`);
        return [1, 3, 5].map(index => parseInt(color.slice(index, index + 2), 16) / 255)
            .map(value => value <= 0.04045 ? value / 12.92 : ((value + 0.055) / 1.055) ** 2.4)
            .reduce((sum, value, index) => sum + value * [0.2126, 0.7152, 0.0722][index], 0);
    };
    for (const [foreground, background, minimum] of [
        ['--theme-text', '--theme-panel', 4.5],
        ['--theme-company-name', '--theme-panel', 4.5],
        ['--theme-input-text', '--theme-input-background', 4.5],
        ['--theme-button-text', '--theme-button-background', 4.5],
        ['--theme-button-text', '--theme-selection-background', 4.5],
        ['--theme-input-border', '--theme-input-background', 3],
        ['--theme-focus', '--theme-panel', 3],
        ['--theme-focus', '--theme-input-background', 3],
        ['--theme-accent', '--theme-selection-background', 3]
    ]) {
        const a = luminance(foreground), b = luminance(background);
        const contrast = (Math.max(a, b) + 0.05) / (Math.min(a, b) + 0.05);
        assert.ok(contrast >= minimum, `${foreground} on ${background}: ${contrast.toFixed(2)} < ${minimum}`);
    }
});

test('administration grids map MudBlazor text colors to the grid theme', () => {
    const css = fs.readFileSync(path.join(__dirname, '..', 'src', 'Harv.Edc.Clients.Blazor', 'wwwroot', 'css', 'app.css'), 'utf8');
    const gridRule = /\.administration-grid\s*\{([^}]*)\}/.exec(css);
    assert.ok(gridRule);
    for (const property of ['--mud-palette-text-primary', '--mud-palette-text-secondary', '--mud-theme-on-surface']) {
        assert.match(gridRule[1], new RegExp(`${property}:\\s*var\\(--theme-grid-text[,)]`));
    }
});
