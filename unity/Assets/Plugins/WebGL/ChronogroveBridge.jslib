mergeInto(LibraryManager.library, {
  ChronogroveBridge_PostRequest: function (envelopePtr) {
    var json = UTF8ToString(envelopePtr);
    if (typeof window !== 'undefined' && typeof window.__chronogroveHandleUnityRequest === 'function') {
      window.__chronogroveHandleUnityRequest(json);
    } else {
      console.warn('[ChronogroveBridge.jslib] Host handler window.__chronogroveHandleUnityRequest not registered.');
    }
  }
});
