import type { } from "@blazingstory/types/browser-dom";
const maxIframesInPool = 5;
const TTLForIFrameInPool = 1 * 60 * 1000; // 1 minutes
//const TTLForIFrameInPool = 5 * 1000;

type IFrameInPool = {
    iframe: HTMLIFrameElement;
    TTLTimer: number;
};

const iframesInPool: IFrameInPool[] & { remove: (iframe: HTMLIFrameElement) => void } = Object.assign([], {
    remove: (iframe: HTMLIFrameElement) => {
        const index = iframesInPool.findIndex(item => item.iframe === iframe);
        if (index >= 0) iframesInPool.splice(index, 1);
    }
});

const iframePoolElement = document.createElement('div');
Object.assign(iframePoolElement.style, {
    position: 'fixed',
    top: '0',
    left: '0',
    width: '0',
    height: '0',
    overflow: 'hidden'
});
document.body.appendChild(iframePoolElement);

class TimeoutError extends Error {
    constructor(message: string) { super(message); }
}

const waitFor = async <T>(arg: { predecate: () => false | T, maxRetryCount?: number, retryInterval?: number }): Promise<T> => {
    let retryCount = 0;
    while (true) {
        const result = arg.predecate();
        if (result !== false) return result;
        if (retryCount >= (arg.maxRetryCount ?? 500)) throw new TimeoutError("Timeout");
        retryCount++;
        await new Promise(resolve => setTimeout(resolve, arg.retryInterval ?? 10));
    }
}

const waitForIFrameReady = async <T>(iframe: HTMLIFrameElement) => {
    return await waitFor({
        predecate: () => {
            if (!iframe.contentWindow) return false;
            if (!iframe.contentWindow.Blazor) return false;
            return ({ contentWindow: iframe.contentWindow, blazor: iframe.contentWindow.Blazor });
        }
    });
}

export const rent = async (containerElement: HTMLElement, initialSrc: string, baseUri: string): Promise<void> => {

    const createIFrame = (src: string): HTMLIFrameElement => {
        const iframe = document.createElement('iframe');
        iframe.src = src;
        return iframe;
    }
    const iframe = iframePoolElement.querySelector('iframe') ?? createIFrame(initialSrc);

    const iframeInPool = iframesInPool.find(item => item.iframe === iframe);
    if (iframeInPool) {
        clearTimeout(iframeInPool.TTLTimer);
        iframesInPool.remove(iframe);
    }

    if (!iframe.parentElement || !containerElement.moveBefore) {
        containerElement.appendChild(iframe);
    } else {
        containerElement.moveBefore(iframe, null);
    }
    iframe.contentWindow?.document.dispatchEvent(new Event('bs:poolediframe:attached'));

    const { contentWindow } = await waitForIFrameReady(iframe);
    if (contentWindow.location.href !== initialSrc) {
        await navigate(iframe, initialSrc, baseUri);
    }
}

export const release = (containerElement: HTMLElement) => {
    const iframe = containerElement.querySelector('iframe');
    if (!iframe) return;

    const currentIFrameCount = iframePoolElement.querySelectorAll('iframe').length;
    if (currentIFrameCount >= maxIframesInPool || !iframePoolElement.moveBefore) {
        iframe.remove();
    }
    else {
        iframePoolElement.moveBefore(iframe, null);
        iframe.contentWindow?.document.dispatchEvent(new Event('bs:poolediframe:released'));
        iframesInPool.push({
            iframe: iframe,
            TTLTimer: setTimeout(() => {
                iframe.remove();
                iframesInPool.remove(iframe);
            }, TTLForIFrameInPool)
        });
    }
}

export const navigate = async (containerOrIFrame: HTMLElement | HTMLIFrameElement, url: string, baseUri: string): Promise<void> => {
    const iframe = (containerOrIFrame.tagName !== "IFRAME" ? containerOrIFrame.querySelector("iframe") : containerOrIFrame) as HTMLIFrameElement | null;
    if (iframe === null) throw new Error("iframe not found");
    const { contentWindow, blazor } = await waitForIFrameReady(iframe);

    if (!contentWindow.location.href.startsWith(baseUri)) {
        contentWindow.location.href = url;
    }
    else {
        const navigateUrl = url.startsWith(baseUri) ? ("./" + url.substring(baseUri.length)) : url;
        // The frame shares the browser history with the manager window, so an entry of its own would put the two out of step.
        // Do not pass an options object, because Blazor in the frame fails to recognize an object of another window.
        blazor.navigateTo(navigateUrl, false, true);
    }
}
