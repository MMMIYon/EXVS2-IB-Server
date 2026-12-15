/**
 * 对应原 WebUIInfinite/Client/wwwroot/js/image-error-policy.js：
 * 默认隐藏加载失败的图片，除非元素显式设置 data-hide-on-error="false"。
 */
export function installImageErrorPolicy(): void {
  const shouldHideOnError = (img: HTMLImageElement): boolean => {
    const policy = img.getAttribute('data-hide-on-error')
    return policy === null || policy.toLowerCase() !== 'false'
  }

  document.addEventListener(
    'error',
    (event) => {
      const target = event.target
      if (!(target instanceof HTMLImageElement)) {
        return
      }
      if (!shouldHideOnError(target)) {
        return
      }
      target.style.display = 'none'
      target.setAttribute('aria-hidden', 'true')
    },
    true,
  )
}
