const keydown = "keydown";
const pointerdown = "pointerdown";
const SessionStateKey = "IFrame.SessionState";
const getHostViewMode = () => window.frameElement?.closest("[data-bs-view-mode]")?.getAttribute("data-bs-view-mode") ?? null;
let hostViewModeSubscription;
export const subscribeHostViewMode = (dotNetRef) => {
    hostViewModeSubscription?.abort();
    hostViewModeSubscription = new AbortController();
    const notify = () => void dotNetRef.invokeMethodAsync("OnHostViewModeChanged", getHostViewMode());
    for (const type of ["bs:poolediframe:attached", "bs:poolediframe:released"]) {
        document.addEventListener(type, notify, { signal: hostViewModeSubscription.signal });
    }
    return getHostViewMode();
};
export const unsubscribeHostViewMode = () => hostViewModeSubscription?.abort();
export const initializeCanvasFrame = () => {
    const wnd = window;
    const doc = document;
    const body = doc.body;
    const htmlElement = body.parentElement;
    body.style.margin = "var(--bs-preview-body-margin, 16px)";
    if (body.style.minHeight === "100vh")
        body.style.removeProperty("min-height");
    const getParentFrame = () => [...wnd.parent.document.querySelectorAll('iframe')].find(f => f.contentWindow === wnd);
    const updateParentFrameType = () => {
        body.dataset.bsParentFrame = getHostViewMode() ?? "unknown";
    };
    const restoreSessionState = () => {
        const sessionState = {
            ...{ zoom: 1 }, ...JSON.parse(sessionStorage.getItem(SessionStateKey) || "{}")
        };
        body.style.zoom = "var(--bs-zoom, 1)";
        body.style.setProperty("--bs-zoom", "" + sessionState.zoom);
        return sessionState;
    };
    const reset = () => {
        updateParentFrameType();
        return restoreSessionState();
    };
    doc.addEventListener("bs:poolediframe:attached", reset);
    const sessionState = reset();
    wnd.addEventListener("message", (event) => {
        const message = event.data;
        if (event.origin !== location.origin)
            return;
        switch (message.action) {
            case "reload":
                location.reload();
                break;
            case "zoom":
                body.style.setProperty('--bs-zoom', '' + message.zoomLevel);
                body.style.zoom = 'var(--bs-zoom, 1)';
                sessionState.zoom = "" + message.zoomLevel;
                sessionStorage.setItem(SessionStateKey, JSON.stringify(sessionState));
                break;
        }
    }, false);
    doc.addEventListener(keydown, event => {
        const targetElement = event.target;
        if (['INPUT', 'TEXTAREA', 'SELECT'].includes(targetElement.tagName))
            return;
        if (targetElement.contentEditable === "true")
            return;
        wnd.parent.postMessage({
            action: keydown,
            eventArgs: {
                key: event.key,
                code: event.code,
                altKey: event.altKey,
                shiftKey: event.shiftKey,
                ctrlKey: event.ctrlKey,
                metaKey: event.metaKey,
            }
        }, location.origin);
    });
    doc.addEventListener(pointerdown, event => {
        wnd.parent.postMessage({
            action: pointerdown
        }, location.origin);
    });
    if (htmlElement) {
        const captureProperty = (element, property) => ({
            value: element.style.getPropertyValue(property),
            priority: element.style.getPropertyPriority(property)
        });
        const restoreProperty = (element, property, saved) => {
            if (saved.value)
                element.style.setProperty(property, saved.value, saved.priority);
            else
                element.style.removeProperty(property);
        };
        const measureHeight = () => {
            const savedHtmlHeight = captureProperty(htmlElement, "height");
            const savedHtmlMinHeight = captureProperty(htmlElement, "min-height");
            const savedBodyHeight = captureProperty(body, "height");
            const savedBodyMinHeight = captureProperty(body, "min-height");
            htmlElement.style.setProperty("height", "auto", "important");
            htmlElement.style.setProperty("min-height", "0", "important");
            body.style.setProperty("height", "auto", "important");
            body.style.setProperty("min-height", "0", "important");
            try {
                const style = wnd.getComputedStyle(body);
                const marginTop = parseFloat(style.marginTop) || 0;
                const marginBottom = parseFloat(style.marginBottom) || 0;
                const zoom = parseFloat(style.getPropertyValue('--bs-zoom')) || 1;
                return Math.ceil((body.scrollHeight + marginTop + marginBottom) * zoom);
            }
            finally {
                restoreProperty(htmlElement, "height", savedHtmlHeight);
                restoreProperty(htmlElement, "min-height", savedHtmlMinHeight);
                restoreProperty(body, "height", savedBodyHeight);
                restoreProperty(body, "min-height", savedBodyMinHeight);
            }
        };
        const resizeObserver = new ResizeObserver(() => {
            const iframeElement = getParentFrame();
            if (iframeElement) {
                const event = new CustomEvent('frameheightchange', {
                    cancelable: false,
                    bubbles: true,
                    detail: { height: measureHeight() }
                });
                iframeElement.dispatchEvent(event);
            }
        });
        resizeObserver.observe(body);
    }
    if (wnd.BlazingStory)
        wnd.BlazingStory.canvasFrameInitialized = true;
    setTimeout(() => htmlElement?.classList.add("_blazing_story_ready_for_visible"), 300);
};
