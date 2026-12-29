/* 燧岚格式转换 - WebView2 SPA：消息桥接、主题、转换/设置/关于界面逻辑 */
(function () {
  "use strict";

  /* ---------------- WebView2 消息桥接 ---------------- */
  let seq = 1;
  const pending = new Map();
  const eventHandlers = {};
  const hostCalls = {};

  const bridge = {
    call(method, params) {
      return new Promise((resolve, reject) => {
        if (!window.chrome || !window.chrome.webview) {
          reject(new Error("WebView2 桥接不可用"));
          return;
        }
        const id = seq++;
        pending.set(id, { resolve, reject });
        window.chrome.webview.postMessage({ id, method, params: params === undefined ? null : params });
      });
    },
    on(event, handler) {
      (eventHandlers[event] = eventHandlers[event] || []).push(handler);
    },
    emit(event, data) {
      (eventHandlers[event] || []).forEach(fn => {
        try { fn(data); } catch (err) { console.error(err); }
      });
    },
    hostCall(method, handler) { hostCalls[method] = handler; },
  };
  window.__scInvoke = (method, params) => bridge.call(method, params);

  if (window.chrome && window.chrome.webview) {
    window.chrome.webview.addEventListener("message", ev => {
      const msg = ev.data;
      if (!msg || typeof msg !== "object") return;

      if (typeof msg.cid === "number") {
        const handler = hostCalls[msg.method];
        Promise.resolve()
          .then(() => handler ? handler(msg.params) : null)
          .then(result => window.chrome.webview.postMessage({ cid: msg.cid, ok: true, result }))
          .catch(err => window.chrome.webview.postMessage({
            cid: msg.cid, ok: false, error: String(err && err.message || err),
          }));
        return;
      }

      if (typeof msg.id === "number" && pending.has(msg.id)) {
        const p = pending.get(msg.id);
        pending.delete(msg.id);
        if (msg.ok) p.resolve(msg.result);
        else p.reject(new Error(msg.error || "调用失败"));
        return;
      }

      if (msg.event) bridge.emit(msg.event, msg.data);
    });
  }

  /* ---------------- 主题与探针 ---------------- */
  const theme = {
    dark: false,
    apply(dark) {
      theme.dark = !!dark;
      document.documentElement.dataset.theme = theme.dark ? "dark" : "light";
    },
  };
  bridge.hostCall("theme.set", p => { theme.apply(p && p.dark); return null; });
  bridge.hostCall("probe.getTheme", () => {
    const cs = getComputedStyle(document.body);
    return { dark: theme.dark, theme: document.documentElement.dataset.theme, background: cs.backgroundColor, text: cs.color };
  });
  bridge.hostCall("probe.click", p => {
    const node = document.querySelector(p && p.selector);
    if (!node) return false;
    node.click();
    return true;
  });
  bridge.hostCall("probe.query", p => {
    const selector = p && p.selector;
    const node = selector ? document.querySelector(selector) : null;
    if (!node) return { exists: false, count: 0, text: "" };
    return {
      exists: true,
      count: document.querySelectorAll(selector).length,
      text: (node.textContent || "").slice(0, 2000),
    };
  });
  bridge.hostCall("probe.invoke", p => bridge.call(p.method, p.params));

  /* ---------------- 工具函数 ---------------- */
  const $ = id => document.getElementById(id);
  const qs = (sel, root) => (root || document).querySelector(sel);

  function el(tag, attrs, children) {
    const node = document.createElement(tag);
    if (attrs) {
      for (const [key, value] of Object.entries(attrs)) {
        if (value === undefined || value === null) continue;
        if (key === "class") node.className = value;
        else if (key === "text") node.textContent = value;
        else if (key.startsWith("on") && typeof value === "function") node.addEventListener(key.slice(2), value);
        else if (key === "checked" || key === "disabled" || key === "value") node[key] = value;
        else node.setAttribute(key, value);
      }
    }
    if (children) {
      for (const child of [].concat(children)) {
        if (child === null || child === undefined) continue;
        node.appendChild(typeof child === "string" ? document.createTextNode(child) : child);
      }
    }
    return node;
  }

  function baseName(path) {
    const parts = String(path || "").split(/[\\/]/);
    return parts[parts.length - 1] || path;
  }

  function dirName(path) {
    const text = String(path || "");
    const index = Math.max(text.lastIndexOf("\\"), text.lastIndexOf("/"));
    return index > 0 ? text.slice(0, index) : "";
  }

  /* ---------------- 主界面 ---------------- */
  const state = {
    init: null,
    settings: {},
    formats: [],
    files: [],
    results: [],
    converting: false,
    pendingUpdate: null,
  };

  async function initMain() {
    $("app").classList.remove("hidden");
    const init = await bridge.call("ui.ready", {});
    state.init = init || {};
    state.settings = state.init.settings || {};
    state.formats = state.init.formats || [];
    state.pendingUpdate = state.init.pendingUpdate || null;

    initUi();
  }

  function initUi() {
    const init = state.init;
    const settings = state.settings;

    theme.apply(init.dark);
    $("version-sub").textContent = `v${init.version}`;
    $("version-text").textContent = `燧岚格式转换 v${init.version}`;
    $("about-data-path").textContent = `数据目录：${init.dataDirectory}`;

    /* 页签 */
    function switchTab(name) {
      document.querySelectorAll(".tab-btn").forEach(b => b.classList.toggle("active", b.dataset.tab === name));
      document.querySelectorAll(".panel").forEach(p => p.classList.toggle("hidden", p.id !== "panel-" + name));
    }
    document.querySelectorAll(".tab-btn").forEach(btn =>
      btn.addEventListener("click", () => switchTab(btn.dataset.tab)));

    /* 输出格式下拉 */
    const formatSelect = $("format-select");
    const settingFormat = $("setting-format");
    state.formats.forEach(f => {
      formatSelect.appendChild(el("option", { value: f.id, text: f.label }));
      settingFormat.appendChild(el("option", { value: f.id, text: f.label }));
    });
    formatSelect.value = settings.defaultFormat || "png";
    settingFormat.value = settings.defaultFormat || "png";

    /* 转换选项初值 */
    const quality = $("quality");
    const qualityValue = $("quality-value");
    quality.value = String(settings.defaultQuality || 95);
    qualityValue.textContent = quality.value;
    quality.addEventListener("input", () => { qualityValue.textContent = quality.value; });
    $("chk-overwrite").checked = !!settings.overwriteExisting;

    /* 设置初值 */
    const settingQuality = $("setting-quality");
    const settingQualityValue = $("setting-quality-value");
    settingQuality.value = String(settings.defaultQuality || 95);
    settingQualityValue.textContent = settingQuality.value;
    settingQuality.addEventListener("input", () => { settingQualityValue.textContent = settingQuality.value; });
    $("setting-overwrite").checked = !!settings.overwriteExisting;
    $("setting-dark").checked = !!settings.darkMode;
    $("setting-updates").checked = !!settings.checkUpdatesOnStartup;
    $("btn-rollback").classList.toggle("hidden", !init.rollbackAvailable);

    /* ---------- 文件选择 ---------- */
    function renderFiles() {
      const list = $("file-list");
      list.innerHTML = "";
      $("files-count").textContent = `${state.files.length} 个文件`;
      $("files-summary").value = state.files.length === 0 ? "" : `已选择 ${state.files.length} 个文件`;
      $("files-summary").placeholder = state.files.length === 0
        ? "尚未选择图片，支持 PNG / JPG / WebP / BMP / GIF / TIFF / ICO"
        : "";
      list.classList.toggle("hidden", state.files.length === 0);
      state.files.forEach((path, index) => {
        const removeBtn = el("button", {
          class: "file-remove",
          title: "移除",
          text: "✕",
          onclick: () => {
            state.files.splice(index, 1);
            renderFiles();
          },
        });
        list.appendChild(el("div", { class: "file-item" }, [
          el("span", { class: "file-name", text: baseName(path) }),
          el("span", { class: "file-path", text: dirName(path), title: path }),
          removeBtn,
        ]));
      });
      $("btn-clear-files").disabled = state.converting || state.files.length === 0;
    }

    function addFiles(paths) {
      if (!Array.isArray(paths)) return;
      for (const path of paths) {
        if (typeof path !== "string" || !path) continue;
        if (!state.files.some(p => p.toLowerCase() === path.toLowerCase()))
          state.files.push(path);
      }
      renderFiles();
    }

    renderFiles();

    $("btn-pick-files").addEventListener("click", async () => {
      if (state.converting) return;
      try {
        const res = await bridge.call("dialog.pickFiles", {});
        addFiles(res && res.paths);
      } catch (err) {
        setConvertStatus("选择文件失败：" + (err && err.message || err), "error");
      }
    });

    $("btn-clear-files").addEventListener("click", () => {
      if (state.converting) return;
      state.files = [];
      state.results = [];
      renderFiles();
      renderResults();
      setConvertStatus("");
      $("progress-wrap").classList.add("hidden");
    });

    $("btn-pick-dir").addEventListener("click", async () => {
      try {
        const res = await bridge.call("dialog.pickFolder", {});
        if (res && res.path) $("output-dir").value = res.path;
      } catch (err) {
        setConvertStatus("选择目录失败：" + (err && err.message || err), "error");
      }
    });

    /* ---------- 转换 ---------- */
    const statusNode = $("convert-status");
    function setConvertStatus(message, kind) {
      statusNode.textContent = message || "";
      statusNode.className = "status" + (kind ? " " + kind : "");
    }

    function setProgress(percent) {
      const wrap = $("progress-wrap");
      const bar = $("progress-bar");
      if (percent === null || percent === undefined) {
        wrap.classList.add("hidden");
        bar.style.width = "0%";
        return;
      }
      wrap.classList.remove("hidden");
      bar.style.width = Math.max(0, Math.min(100, percent)) + "%";
    }

    function setConverting(active) {
      state.converting = active;
      $("btn-convert").disabled = active || state.files.length === 0;
      $("btn-cancel").classList.toggle("hidden", !active);
      $("btn-pick-files").disabled = active;
      $("btn-pick-dir").disabled = active;
      $("btn-clear-files").disabled = active || state.files.length === 0;
      formatSelect.disabled = active;
      quality.disabled = active;
      $("chk-overwrite").disabled = active;
    }

    function renderResults() {
      const body = $("results-body");
      body.innerHTML = "";
      $("results-count").textContent = `${state.results.length} 条`;
      if (state.results.length === 0) {
        body.appendChild(el("tr", { class: "empty-row" }, [
          el("td", { colspan: "4", text: "暂无转换结果" }),
        ]));
        return;
      }
      for (const item of state.results) {
        const outputCell = item.output
          ? el("td", { class: "cell-path", title: item.output }, [
              document.createTextNode(baseName(item.output) + " "),
              el("button", {
                class: "link-btn",
                text: "定位",
                title: item.output,
                onclick: () => bridge.call("app.revealPath", { path: item.output }).catch(() => {}),
              }),
            ])
          : el("td", { class: "cell-path", text: "—" });
        const inputCell = el("td", { class: "cell-path", title: item.input, text: baseName(item.input) });
        const statusCell = el("td", {}, [
          el("span", {
            class: "tag " + (item.success ? "success" : "error"),
            text: item.success ? "成功" : "失败",
          }),
        ]);
        const errorCell = el("td", { class: "cell-error", title: item.error || "", text: item.error || "" });
        body.appendChild(el("tr", {}, [inputCell, outputCell, statusCell, errorCell]));
      }
    }

    renderResults();

    $("btn-convert").addEventListener("click", async () => {
      if (state.converting) return;
      if (state.files.length === 0) {
        setConvertStatus("请先选择图片", "error");
        return;
      }

      const maxWidth = parseInt($("max-width").value, 10);
      const maxHeight = parseInt($("max-height").value, 10);
      if (Number.isNaN(maxWidth) || Number.isNaN(maxHeight) || maxWidth < 0 || maxHeight < 0) {
        setConvertStatus("最大宽度 / 高度需为非负整数", "error");
        return;
      }

      const payload = {
        files: state.files.slice(),
        format: formatSelect.value,
        quality: parseInt(quality.value, 10) || 95,
        outputDirectory: $("output-dir").value.trim(),
        overwriteExisting: $("chk-overwrite").checked,
        maxWidth,
        maxHeight,
      };

      setConverting(true);
      setProgress(0);
      setConvertStatus("正在转换...");
      try {
        const result = await bridge.call("convert.start", payload);
        if (!result || !result.ok) {
          setConvertStatus((result && result.error) || "转换失败", "error");
          return;
        }
        state.results = result.results || [];
        renderResults();
        setProgress(100);
        const failed = result.totalCount - result.successCount;
        let message = `完成：${result.successCount}/${result.totalCount}`;
        if (failed > 0) message += `，失败 ${failed} 个`;
        if (result.cancelled) message += "（已取消）";
        setConvertStatus(message, failed === 0 && !result.cancelled ? "success" : "error");
      } catch (err) {
        setConvertStatus("转换失败：" + (err && err.message || err), "error");
      } finally {
        setConverting(false);
      }
    });

    $("btn-cancel").addEventListener("click", () => {
      if (!state.converting) return;
      bridge.call("convert.cancel", {}).then(() => setConvertStatus("正在取消...")).catch(() => {});
    });

    bridge.on("convert.progress", data => {
      if (!data || !state.converting) return;
      setProgress(Number(data.percent) || 0);
      setConvertStatus(`正在转换 ${data.processedFiles}/${data.totalFiles}：${baseName(data.currentFile)}`);
    });

    bridge.on("files.forwarded", data => {
      if (!data || !Array.isArray(data.paths)) return;
      addFiles(data.paths);
      switchTab("convert");
    });

    /* ---------- 设置 ---------- */
    $("btn-save-settings").addEventListener("click", async () => {
      const saveResult = $("save-result");
      const payload = {
        defaultFormat: settingFormat.value,
        defaultQuality: parseInt(settingQuality.value, 10) || 95,
        overwriteExisting: $("setting-overwrite").checked,
        darkMode: $("setting-dark").checked,
        checkUpdatesOnStartup: $("setting-updates").checked,
      };
      try {
        const res = await bridge.call("settings.save", payload);
        if (!res || !res.ok) {
          saveResult.className = "status error";
          saveResult.textContent = (res && res.error) || "保存失败";
          return;
        }
        saveResult.className = "status success";
        saveResult.textContent = "设置已保存并生效";
        state.settings = res.settings;
        formatSelect.value = res.settings.defaultFormat;
        quality.value = String(res.settings.defaultQuality);
        qualityValue.textContent = quality.value;
        $("chk-overwrite").checked = !!res.settings.overwriteExisting;
        theme.apply(res.settings.darkMode);
        $("btn-rollback").classList.toggle("hidden", !res.rollbackAvailable);
      } catch (err) {
        saveResult.className = "status error";
        saveResult.textContent = "保存失败：" + (err && err.message || err);
      }
    });

    /* ---------- 关于 / 更新 ---------- */
    const updateStatus = $("update-status");
    const updateProgressWrap = $("update-progress-wrap");
    const updateProgressBar = $("update-progress-bar");
    const btnApply = $("btn-apply-update");
    let updateBusy = false;

    function setUpdateStatus(message, color) {
      updateStatus.textContent = message || "";
      updateStatus.style.color = color || "";
    }

    function applyUpdateEvent(data) {
      if (!data) return;
      if (data.state === "downloading" || data.state === "applying") {
        updateProgressWrap.classList.remove("hidden");
        updateProgressBar.style.width = (Number(data.progress) || 0) + "%";
      } else {
        updateProgressWrap.classList.add("hidden");
      }
      if (data.state === "available") {
        state.pendingUpdate = { version: data.version };
        btnApply.classList.remove("hidden");
      }
      if (data.message) {
        const color = data.state === "error" ? "var(--danger)"
          : data.state === "applying" || data.state === "up-to-date" ? "var(--success)"
          : data.state === "available" ? "var(--accent)" : "";
        setUpdateStatus(data.message, color);
      }
    }

    if (init.updateStatus) applyUpdateEvent(init.updateStatus);
    if (state.pendingUpdate) applyUpdateEvent({
      state: "available",
      version: state.pendingUpdate.version,
      message: state.pendingUpdate.message,
    });

    bridge.on("update.status", applyUpdateEvent);
    bridge.on("theme.changed", data => theme.apply(data && data.dark));

    $("btn-check-update").addEventListener("click", async () => {
      if (updateBusy) return;
      updateBusy = true;
      updateProgressWrap.classList.add("hidden");
      setUpdateStatus("正在检查更新...");
      try {
        const res = await bridge.call("update.check", {});
        if (!res) return;
        if (res.status === "available") {
          state.pendingUpdate = { version: res.version };
          btnApply.classList.remove("hidden");
          setUpdateStatus(res.message, "var(--accent)");
        } else if (res.status === "up-to-date") {
          state.pendingUpdate = null;
          btnApply.classList.add("hidden");
          setUpdateStatus(res.message, "var(--success)");
        } else {
          setUpdateStatus(res.error || "检查更新失败", "var(--danger)");
        }
      } catch (err) {
        setUpdateStatus("检查更新失败：" + (err && err.message || err), "var(--danger)");
      } finally {
        updateBusy = false;
      }
    });

    btnApply.addEventListener("click", async () => {
      if (updateBusy) return;
      updateBusy = true;
      btnApply.disabled = true;
      setUpdateStatus("准备下载更新...");
      try {
        const res = await bridge.call("update.apply", {});
        if (res && res.ok === false) {
          setUpdateStatus(res.error || "更新失败", "var(--danger)");
          btnApply.disabled = false;
        }
      } catch (err) {
        setUpdateStatus("更新失败：" + (err && err.message || err), "var(--danger)");
        btnApply.disabled = false;
      } finally {
        updateBusy = false;
      }
    });

    $("btn-rollback").addEventListener("click", async () => {
      if (updateBusy) return;
      updateBusy = true;
      try {
        const res = await bridge.call("update.rollback", {});
        if (res && res.ok === false) {
          setUpdateStatus(res.error || "回滚失败", "var(--danger)");
          updateBusy = false;
        }
      } catch (err) {
        setUpdateStatus("回滚失败：" + (err && err.message || err), "var(--danger)");
        updateBusy = false;
      }
    });

    $("btn-open-log").addEventListener("click", () => bridge.call("app.openFolder", { which: "log" }).catch(() => {}));
    $("btn-open-data").addEventListener("click", () => bridge.call("app.openFolder", { which: "data" }).catch(() => {}));
    $("btn-exit").addEventListener("click", () => bridge.call("app.exit", {}).catch(() => {}));

    /* 启动时由命令行 / 二次启动传入的文件 */
    if (Array.isArray(init.initialFiles) && init.initialFiles.length > 0)
      addFiles(init.initialFiles);
  }

  initMain().catch(err => {
    const app = $("app");
    if (app) app.classList.remove("hidden");
    document.body.appendChild(el("div", {
      style: "padding:24px;color:#dc2626",
      text: "界面初始化失败：" + (err && err.message || err),
    }));
  });
})();
