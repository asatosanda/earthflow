mergeInto(LibraryManager.library, {
  PageReducedMotion: function () {
    return window.matchMedia("(prefers-reduced-motion: reduce)").matches ? 1 : 0;
  }
});
