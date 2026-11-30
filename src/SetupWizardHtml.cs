using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace SearchBrowser
{
    public static class SetupWizardHtml
    {
        public static string Build()
        {
            var p = Store.Prefs ?? new AppPreferences();
            string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);

            var foundList = new List<string>();
            if (Directory.Exists(Path.Combine(localAppData, @"Google\Chrome"))) foundList.Add("Chrome");
            if (Directory.Exists(Path.Combine(localAppData, @"Microsoft\Edge"))) foundList.Add("Edge");
            if (Directory.Exists(Path.Combine(localAppData, @"BraveSoftware\Brave-Browser"))) foundList.Add("Brave");
            if (Directory.Exists(Path.Combine(appData, @"Opera Software\Opera GX Stable"))) foundList.Add("Opera GX");
            if (Directory.Exists(Path.Combine(appData, @"Mozilla\Firefox"))) foundList.Add("Firefox");
            if (Directory.Exists(Path.Combine(localAppData, @"Packages\TheBrowserCompany.Arc_ttt1ap7aakyb4"))) foundList.Add("Arc");
            if (Directory.Exists(Path.Combine(localAppData, @"Ardia"))) foundList.Add("Ardia");
            if (Directory.Exists(Path.Combine(appData, @"zen"))) foundList.Add("Zen");

            var foundJson = new StringBuilder("[");
            for (int i = 0; i < foundList.Count; i++)
            {
                if (i > 0) foundJson.Append(",");
                foundJson.Append("\"").Append(foundList[i]).Append("\"");
            }
            foundJson.Append("]");

            bool dark = Palette.IsDark;
            string bg = dark ? "#0E0E10" : "#ECEFF4";
            string card = dark ? "#161618" : "#FCFCFE";
            string panel = dark ? "#1E1E21" : "#E4E9F1";
            string border = dark ? "#2C2C31" : "#C4CDD9";
            string ink = dark ? "#F2F2F4" : "#14181F";
            string muted = dark ? "#8E8E98" : "#525B6C";
            string pillBg = dark ? "#F2F2F4" : "#14181F";
            string pillFg = dark ? "#111113" : "#FCFCFE";
            string tabLay = string.IsNullOrEmpty(p.TabLayout) ? "Left" : p.TabLayout;
            string wbStyle = string.IsNullOrEmpty(p.WindowButtonsStyle) ? "TrafficLights" : p.WindowButtonsStyle;
            string look = string.IsNullOrEmpty(p.Appearance) ? "System" : p.Appearance;
            string eng = string.IsNullOrEmpty(p.SearchEngineName) ? "Google" : p.SearchEngineName;

            return @"<!DOCTYPE html>
<html>
<head>
<meta charset='utf-8'>
<title>Welcome to Search</title>
<style>
  :root {
    --bg: " + bg + @";
    --card: " + card + @";
    --panel: " + panel + @";
    --border: " + border + @";
    --ink: " + ink + @";
    --muted: " + muted + @";
    --accent: #EAB308;
    --pill-bg: " + pillBg + @";
    --pill-fg: " + pillFg + @";
  }
  * { box-sizing: border-box; margin: 0; padding: 0; }
  html, body {
    height: 100%;
    background: var(--bg);
    color: var(--ink);
    font-family: 'Segoe UI Variable Text', 'Segoe UI', system-ui, sans-serif;
    display: flex;
    align-items: center;
    justify-content: center;
    user-select: none;
    overflow: hidden;
  }
  .shell {
    width: 900px;
    max-width: 94vw;
    height: 556px;
    max-height: 90vh;
    background: var(--card);
    border: 1px solid var(--border);
    border-radius: 18px;
    display: grid;
    grid-template-columns: 1.05fr 1fr;
    padding: 18px;
    gap: 18px;
    box-shadow: 0 24px 64px rgba(0,0,0,0.38);
  }
  .left {
    display: flex;
    flex-direction: column;
    padding: 14px 14px 10px 16px;
    min-height: 0;
  }
  .right {
    background: var(--panel);
    border: 1px solid var(--border);
    border-radius: 13px;
    display: flex;
    flex-direction: column;
    align-items: center;
    justify-content: center;
    padding: 22px;
    position: relative;
    overflow: hidden;
  }
  .bars {
    display: flex;
    gap: 6px;
    margin-bottom: 10px;
  }
  .bar {
    width: 24px;
    height: 3px;
    border-radius: 99px;
    background: var(--border);
    transition: background .2s ease;
  }
  .bar.on { background: var(--accent); }
  .step-tag {
    font-size: 11px;
    letter-spacing: 0.08em;
    color: var(--muted);
    font-weight: 600;
    margin-bottom: 14px;
  }
  .cursive {
    font-family: 'Segoe Script', 'Georgia', serif;
    font-style: italic;
    font-size: 17px;
    color: var(--muted);
    margin-bottom: 2px;
  }
  h1 {
    font-size: 27px;
    font-weight: 700;
    letter-spacing: -0.02em;
    line-height: 1.18;
    margin-bottom: 8px;
  }
  .sub {
    font-size: 13px;
    color: var(--muted);
    margin-bottom: 18px;
    line-height: 1.45;
  }
  .body-area {
    flex: 1;
    overflow-y: auto;
    padding-right: 4px;
  }
  .sec-lbl {
    font-size: 11.5px;
    color: var(--muted);
    font-weight: 600;
    margin: 8px 0 8px;
  }
  .grid {
    display: grid;
    grid-template-columns: repeat(4, 1fr);
    gap: 8px;
    margin-bottom: 12px;
  }
  .tile {
    background: var(--panel);
    border: 1px solid var(--border);
    border-radius: 11px;
    padding: 10px 6px;
    display: flex;
    flex-direction: column;
    align-items: center;
    gap: 6px;
    cursor: pointer;
    position: relative;
    transition: border-color .15s, transform .12s;
  }
  .tile:hover { border-color: var(--muted); transform: translateY(-1px); }
  .tile.on { border-color: var(--ink); box-shadow: inset 0 0 0 1px var(--ink); }
  .tile .chk {
    position: absolute;
    top: 5px;
    right: 5px;
    width: 15px;
    height: 15px;
    border-radius: 50%;
    background: var(--ink);
    color: var(--card);
    font-size: 10px;
    display: none;
    align-items: center;
    justify-content: center;
    font-weight: 700;
  }
  .tile.on .chk { display: flex; }
  .tile-ic {
    width: 24px;
    height: 24px;
    border-radius: 7px;
    display: flex;
    align-items: center;
    justify-content: center;
    font-size: 13px;
    font-weight: 700;
  }
  .tile-name { font-size: 11px; color: var(--ink); text-align: center; }

  .import-box {
    background: var(--panel);
    border: 1px solid var(--border);
    border-radius: 12px;
    padding: 12px 14px;
    display: flex;
    align-items: center;
    justify-content: space-between;
    gap: 10px;
    margin-top: 6px;
  }
  .import-title { font-size: 12.5px; font-weight: 600; }
  .import-sub { font-size: 11px; color: var(--muted); margin-top: 2px; }

  .radio-list { display: flex; flex-direction: column; gap: 9px; }
  .radio-card {
    background: var(--panel);
    border: 1px solid var(--border);
    border-radius: 12px;
    padding: 13px 14px;
    display: flex;
    align-items: center;
    gap: 12px;
    cursor: pointer;
    transition: border-color .15s;
  }
  .radio-card:hover { border-color: var(--muted); }
  .radio-card.on { border-color: var(--ink); }
  .dot {
    width: 16px;
    height: 16px;
    border-radius: 50%;
    border: 1.5px solid var(--muted);
    display: flex;
    align-items: center;
    justify-content: center;
    flex: none;
  }
  .radio-card.on .dot { border-color: var(--ink); background: var(--ink); }
  .radio-card.on .dot::after { content: ''; width: 6px; height: 6px; border-radius: 50%; background: var(--card); }
  .rc-title { font-size: 13px; font-weight: 600; }
  .rc-sub { font-size: 11.5px; color: var(--muted); margin-top: 2px; }

  .foot {
    display: flex;
    align-items: center;
    gap: 10px;
    padding-top: 14px;
  }
  .btn-back {
    width: 34px;
    height: 34px;
    border-radius: 50%;
    border: 1px solid var(--border);
    background: transparent;
    color: var(--ink);
    cursor: pointer;
    font-size: 14px;
    display: flex;
    align-items: center;
    justify-content: center;
  }
  .btn-primary {
    height: 36px;
    padding: 0 20px;
    border-radius: 999px;
    border: none;
    background: var(--pill-bg);
    color: var(--pill-fg);
    font-weight: 600;
    font-size: 13px;
    cursor: pointer;
  }
  .btn-ghost {
    height: 36px;
    padding: 0 16px;
    border-radius: 999px;
    border: 1px solid var(--border);
    background: transparent;
    color: var(--muted);
    font-size: 12.5px;
    cursor: pointer;
  }
  .btn-ghost:hover { color: var(--ink); border-color: var(--muted); }
  .btn-sm {
    height: 30px;
    padding: 0 13px;
    border-radius: 999px;
    border: 1px solid var(--border);
    background: var(--card);
    color: var(--ink);
    font-size: 12px;
    font-weight: 600;
    cursor: pointer;
    flex: none;
  }

  /* Live Mini-Browser Mockup on Right */
  .mock {
    width: 100%;
    max-width: 356px;
    height: 236px;
    border-radius: 12px;
    border: 1px solid var(--border);
    overflow: hidden;
    display: flex;
    flex-direction: column;
    box-shadow: 0 14px 34px rgba(0,0,0,0.32);
    transition: background .2s, color .2s;
  }
  .mock.dark { background: #141416; color: #EDEDED; }
  .mock.light { background: #DFE4EC; color: #14181F; }
  .mock-top {
    height: 26px;
    display: flex;
    align-items: center;
    justify-content: space-between;
    padding: 0 10px;
    font-size: 10px;
  }
  .mock-dots { display: flex; gap: 5px; }
  .mock-dots span { width: 8px; height: 8px; border-radius: 50%; }
  .mock-body { flex: 1; display: flex; padding: 0 7px 7px 7px; gap: 7px; min-height: 0; }
  .mock-side {
    width: 88px;
    display: flex;
    flex-direction: column;
    gap: 5px;
    padding-top: 4px;
  }
  .mock-tab {
    height: 16px;
    border-radius: 5px;
    background: rgba(128,128,128,0.16);
    padding: 0 6px;
    font-size: 8.5px;
    display: flex;
    align-items: center;
    opacity: 0.85;
  }
  .mock-tab.act { background: rgba(128,128,128,0.32); font-weight: 600; opacity: 1; }
  .mock-page {
    flex: 1;
    border-radius: 8px;
    padding: 14px;
    display: flex;
    flex-direction: column;
    justify-content: center;
    gap: 8px;
    position: relative;
  }
  .mock.dark .mock-page { background: #1E1E22; border: 1px solid #2F2F35; }
  .mock.light .mock-page { background: #FCFCFE; border: 1px solid #C4CDD9; }
  .mock-hero { height: 58px; border-radius: 6px; background: linear-gradient(135deg, #2B4157, #3E5A4C); position: relative; }
  .mock-hero::after { content: ''; position: absolute; right: 16px; top: 12px; width: 12px; height: 12px; border-radius: 50%; background: #EAB308; }
  .mock-line { height: 6px; border-radius: 3px; background: currentColor; opacity: 0.18; }
  .mock-cmd {
    position: absolute;
    left: 16px;
    right: 16px;
    top: 38%;
    height: 28px;
    border-radius: 8px;
    background: #28282E;
    border: 1px solid #44444E;
    color: #EDEDED;
    font-size: 9.5px;
    display: flex;
    align-items: center;
    padding: 0 10px;
    box-shadow: 0 10px 24px rgba(0,0,0,0.45);
  }
  .badge-pill {
    margin-top: 16px;
    padding: 5px 12px;
    border-radius: 999px;
    background: var(--card);
    border: 1px solid var(--border);
    font-size: 11.5px;
    color: var(--muted);
  }
  .transfer-box {
    display: flex;
    flex-direction: column;
    align-items: center;
    gap: 14px;
  }
  .big-icon {
    width: 56px;
    height: 56px;
    border-radius: 15px;
    background: var(--card);
    border: 1px solid var(--border);
    display: flex;
    align-items: center;
    justify-content: center;
    font-size: 24px;
    font-weight: 700;
  }
</style>
</head>
<body>
<div class='shell'>
  <div class='left'>
    <div class='bars' id='bars'></div>
    <div class='step-tag' id='stepTag'></div>
    <div class='cursive' id='cursiveHdr' style='display:none'>welcome to</div>
    <h1 id='title'></h1>
    <div class='sub' id='sub'></div>
    <div class='body-area' id='bodyArea'></div>
    <div class='foot'>
      <button class='btn-back' id='btnBack' onclick='prevStep()' style='display:none'>&#8249;</button>
      <button class='btn-primary' id='btnNext' onclick='nextStep()'>Continue</button>
      <button class='btn-ghost' onclick='finish(true)'>Skip</button>
    </div>
  </div>
  <div class='right' id='rightPanel'></div>
</div>

<script>
  var foundBrowsers = " + foundJson.ToString() + @";
  var allBrowsers = ['Chrome', 'Edge', 'Opera GX', 'Firefox', 'Brave', 'Arc', 'Ardia', 'Zen', 'Starting fresh'];
  var state = {
    step: 0,
    from: foundBrowsers.length > 0 ? foundBrowsers[0] : 'Starting fresh',
    tabLayout: '" + tabLay + @"',
    alwaysBar: " + (p.AlwaysShowAddressBar ? "true" : "false") + @",
    ctrlTOpens: 'newtab',
    look: '" + look + @"',
    wb: '" + wbStyle + @"',
    engine: '" + eng + @"',
    importedMsg: ''
  };

  function post(obj) {
    if (window.chrome && window.chrome.webview) window.chrome.webview.postMessage(JSON.stringify(obj));
  }
  function setPref(k, v) { post({ type: 'setupPref', key: k, value: String(v) }); }

  function browserIcon(b, sz) {
    var s = sz || 22;
    var map = {
      'Chrome': 'https://www.google.com/s2/favicons?sz=64&domain=google.com/chrome',
      'Edge': 'https://www.google.com/s2/favicons?sz=64&domain=microsoft.com/edge',
      'Firefox': 'https://www.google.com/s2/favicons?sz=64&domain=firefox.com',
      'Brave': 'https://www.google.com/s2/favicons?sz=64&domain=brave.com',
      'Opera GX': 'https://www.google.com/s2/favicons?sz=64&domain=opera.com/gx',
      'Arc': 'https://www.google.com/s2/favicons?sz=64&domain=arc.net',
      'Ardia': 'https://www.google.com/s2/favicons?sz=64&domain=github.com/ardia-browser',
      'Zen': 'https://www.google.com/s2/favicons?sz=64&domain=zen-browser.app'
    };
    if (map[b]) {
      return ""<img src='"" + map[b] + ""' width='"" + s + ""' height='"" + s + ""' style='border-radius:5px;object-fit:contain;display:block' />"";
    }
    return ""<span style='font-size:"" + Math.round(s * 0.72) + ""px'>&#10024;</span>"";
  }

  function applyPageTheme(mode) {
    var isDark = mode === 'Dark' || (mode === 'System' && " + (dark ? "true" : "false") + @");
    var r = document.documentElement.style;
    r.setProperty('--bg', isDark ? '#0E0E10' : '#ECEFF4');
    r.setProperty('--card', isDark ? '#161618' : '#FCFCFE');
    r.setProperty('--panel', isDark ? '#1E1E21' : '#E4E9F1');
    r.setProperty('--border', isDark ? '#2C2C31' : '#C4CDD9');
    r.setProperty('--ink', isDark ? '#F2F2F4' : '#14181F');
    r.setProperty('--muted', isDark ? '#8E8E98' : '#525B6C');
    r.setProperty('--pill-bg', isDark ? '#F2F2F4' : '#14181F');
    r.setProperty('--pill-fg', isDark ? '#111113' : '#FCFCFE');
  }

  function renderBars() {
    var b = document.getElementById('bars');
    var h = '';
    for (var i = 1; i <= 7; i++) h += ""<div class='bar "" + (state.step >= i ? 'on' : '') + ""'></div>"";
    b.innerHTML = h;
    document.getElementById('stepTag').textContent = state.step === 0 ? 'OPTIONAL SETUP' : ('STEP ' + state.step + ' OF 7');
    document.getElementById('btnBack').style.display = state.step > 0 ? 'flex' : 'none';
    document.getElementById('btnNext').textContent = state.step === 0 ? 'Get Started' : (state.step === 7 ? 'Start Browsing' : 'Continue');
  }

  function renderMock(mode) {
    var isDark = state.look === 'Dark' || (state.look === 'System' && " + (dark ? "true" : "false") + @");
    var topTabs = state.tabLayout === 'Top';
    var rightBtns = state.wb !== 'TrafficLights';
    var topBar = ""<div class='mock-top'>"" +
      (rightBtns ? ""<span></span><span style='opacity:.7;letter-spacing:3px'>&#8211; &#9633; &#215;</span>""
                 : ""<div class='mock-dots'><span style='background:#FF5F56'></span><span style='background:#FFBD2E'></span><span style='background:#27C93F'></span></div><span></span>"") +
      ""</div>"";
    var sideHtml = topTabs ? """" : (""<div class='mock-side'>"" +
      (state.alwaysBar ? ""<div class='mock-tab' style='opacity:.65'>search.app</div>"" : """") +
      ""<div class='mock-tab act'>Field Notes</div><div class='mock-tab'>Inbox</div><div class='mock-tab'>Focus mix</div><div class='mock-tab' style='opacity:.5'>+ New Tab</div></div>"");
    var pageInner = mode === 'cmd'
      ? ""<div class='mock-hero'></div><div class='mock-cmd'>Search or enter address...</div>""
      : (mode === 'newtab'
          ? ""<div style='margin:auto;width:78%;height:22px;border-radius:7px;background:rgba(128,128,128,.2);display:flex;align-items:center;padding:0 8px;font-size:8.5px;opacity:.75'>Search or enter address</div>""
          : ""<div class='mock-hero'></div><div class='mock-line' style='width:62%'></div><div class='mock-line' style='width:86%'></div>"");
    return ""<div class='mock "" + (isDark ? 'dark' : 'light') + ""'>"" + topBar +
      ""<div class='mock-body'>"" + sideHtml + ""<div class='mock-page'>"" + pageInner + ""</div></div></div>"";
  }

  function render() {
    renderBars();
    var cHdr = document.getElementById('cursiveHdr');
    var title = document.getElementById('title');
    var sub = document.getElementById('sub');
    var body = document.getElementById('bodyArea');
    var right = document.getElementById('rightPanel');
    cHdr.style.display = state.step === 0 ? 'block' : 'none';

    if (state.step === 0) {
      title.textContent = 'A Simpler Browser';
      sub.textContent = 'Fast, calm, and built natively for Windows. Answer a few quick questions to tailor Search to how you browse — or skip anytime.';
      body.innerHTML = ""<div class='import-box'><div><div class='import-title'>Takes under 30 seconds</div><div class='import-sub'>Switch tabs, look, window buttons, and import from Arc, Ardia, Opera GX, Chrome, Edge, Zen, or Firefox.</div></div></div>"";
      right.innerHTML = renderMock('normal') + ""<div class='badge-pill'>Search for Windows</div>"";
    }
    else if (state.step === 1) {
      title.textContent = 'Where are you coming from?';
      sub.textContent = 'Search sets itself up the way you are used to.';
      var foundHtml = '';
      var othersHtml = '';
      allBrowsers.forEach(function(b) {
        var on = state.from === b ? 'on' : '';
        var card = ""<div class='tile "" + on + ""' onclick=\""pickFrom('"" + b + ""')\""><span class='chk'>&#10003;</span><div class='tile-ic'>"" + browserIcon(b, 22) + ""</div><div class='tile-name'>"" + b + ""</div></div>"";
        if (foundBrowsers.indexOf(b) >= 0) foundHtml += card; else othersHtml += card;
      });
      body.innerHTML = (foundHtml ? ""<div class='sec-lbl'>Found on this PC</div><div class='grid'>"" + foundHtml + ""</div>"" : """") +
        ""<div class='sec-lbl'>Others</div><div class='grid'>"" + othersHtml + ""</div>"" +
        ""<div class='import-box'><div><div class='import-title'>Bring your stuff from "" + state.from + ""</div><div class='import-sub'>"" + (state.importedMsg || 'Bookmarks from your installed browsers.') + ""</div></div><button class='btn-sm' onclick='doImport()'>Import...</button></div>"";
      right.innerHTML = ""<div class='transfer-box'><div class='big-icon'>"" + browserIcon(state.from, 30) + ""</div><div style='color:var(--muted)'>&#8595;</div><div class='big-icon' style='background:var(--pill-bg);color:var(--pill-fg)'>S</div><div class='badge-pill'>Starts out "" + state.from + ""-style</div></div>"";
    }
    else if (state.step === 2) {
      title.textContent = 'Where do your tabs go?';
      sub.textContent = 'Your window changes as you pick.';
      body.innerHTML = ""<div class='radio-list'>"" +
        radio('In the sidebar', 'A tall list down the side, as in Arc', state.tabLayout !== 'Top', ""pickTab('Left')"") +
        radio('Along the top', 'Classic tabs above the page', state.tabLayout === 'Top', ""pickTab('Top')"") + ""</div>"";
      right.innerHTML = renderMock('normal') + ""<div class='badge-pill'>"" + (state.tabLayout === 'Top' ? 'Top tabs' : 'Sidebar tabs') + ""</div>"";
    }
    else if (state.step === 3) {
      title.textContent = 'Where is the address bar?';
      sub.textContent = 'Keep it always visible or calm and out of the way.';
      body.innerHTML = ""<div class='radio-list'>"" +
        radio('Always visible in the sidebar', 'On top of your tabs, as in Arc', state.alwaysBar, 'pickBar(true)') +
        radio('Quiet until Ctrl+L', 'Maximum room for your pages', !state.alwaysBar, 'pickBar(false)') + ""</div>"";
      right.innerHTML = renderMock('normal') + ""<div class='badge-pill'>"" + (state.alwaysBar ? 'Always-visible address bar' : 'Quiet mode') + ""</div>"";
    }
    else if (state.step === 4) {
      title.textContent = 'What does Ctrl+T open?';
      sub.textContent = 'What you see when you open a new tab.';
      body.innerHTML = ""<div class='radio-list'>"" +
        radio('The New Tab page', 'Your bookmarks and a clean search box', state.ctrlTOpens === 'newtab', ""pickCtrlT('newtab')"") +
        radio('The command bar', 'Start typing right away, as in Arc', state.ctrlTOpens === 'cmd', ""pickCtrlT('cmd')"") + ""</div>"";
      right.innerHTML = renderMock(state.ctrlTOpens === 'cmd' ? 'cmd' : 'newtab') + ""<div class='badge-pill'>Ctrl+T</div>"";
    }
    else if (state.step === 5) {
      title.textContent = 'Pick your look';
      sub.textContent = 'Light, dark, or match Windows automatically.';
      body.innerHTML = ""<div class='radio-list'>"" +
        radio('Light mode', 'Crisp cool blue-slate daylight theme', state.look === 'Light', ""pickLook('Light')"") +
        radio('Dark mode', 'Deep, calm dark theme', state.look === 'Dark', ""pickLook('Dark')"") +
        radio('Auto (Match Windows)', 'Follows your Windows light/dark schedule', state.look === 'System', ""pickLook('System')"") + ""</div>"";
      right.innerHTML = renderMock('normal') + ""<div class='badge-pill'>"" + state.look + "" theme</div>"";
    }
    else if (state.step === 6) {
      title.textContent = 'Window buttons';
      sub.textContent = 'Choose where minimize, maximize, and close live.';
      body.innerHTML = ""<div class='radio-list'>"" +
        radio('Windows buttons (Top-right)', 'Classic minimize, maximize, close on the right', state.wb !== 'TrafficLights', ""pickWb('Inline')"") +
        radio('macOS Traffic lights (Top-left)', 'Red, yellow, green dots on the left', state.wb === 'TrafficLights', ""pickWb('TrafficLights')"") + ""</div>"";
      right.innerHTML = renderMock('normal') + ""<div class='badge-pill'>"" + (state.wb === 'TrafficLights' ? 'Traffic lights (Left)' : 'Windows (Right)') + ""</div>"";
    }
    else if (state.step === 7) {
      title.textContent = 'Default search engine';
      sub.textContent = 'Choose where searches from the address bar go.';
      body.innerHTML = ""<div class='radio-list'>"" +
        ['Google', 'DuckDuckGo', 'Bing', 'Perplexity', 'Kagi'].map(function(e) {
          return radio(e, 'Search with ' + e, state.engine === e, ""pickEng('"" + e + ""')"");
        }).join('') + ""</div>"";
      right.innerHTML = renderMock('newtab') + ""<div class='badge-pill'>Ready · "" + state.engine + ""</div>"";
    }
  }

  function radio(t, s, on, fn) {
    return ""<div class='radio-card "" + (on ? 'on' : '') + ""' onclick=\"""" + fn + ""\""><div class='dot'></div><div><div class='rc-title'>"" + t + ""</div><div class='rc-sub'>"" + s + ""</div></div></div>"";
  }
  function pickFrom(b) { state.from = b; render(); }
  function pickTab(l) { state.tabLayout = l; setPref('TabLayout', l); render(); }
  function pickBar(v) { state.alwaysBar = v; setPref('AlwaysShowAddressBar', v); render(); }
  function pickCtrlT(v) { state.ctrlTOpens = v; render(); }
  function pickLook(v) { state.look = v; applyPageTheme(v); setPref('Appearance', v); render(); }
  function pickWb(v) { state.wb = v; setPref('WindowButtonsStyle', v); render(); }
  function pickEng(v) { state.engine = v; setPref('SearchEngine', v); render(); }
  function doImport() { state.importedMsg = 'Importing...'; render(); post({ type: 'setupImport' }); }
  function nextStep() { if (state.step < 7) { state.step++; render(); } else { finish(false); } }
  function prevStep() { if (state.step > 0) { state.step--; render(); } }
  function finish(skipped) { post({ type: 'setupFinish', skipped: !!skipped }); }

  window.__onSetupImported = function(msg) { state.importedMsg = msg; render(); };
  render();
</script>
</body>
</html>";
        }
    }
}
