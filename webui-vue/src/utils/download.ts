/** 触发浏览器下载（对应原 wwwroot/js/download.js，用于存档导出到本地） */
export function downloadFile(url: string): void {
  const link = document.createElement('a')
  link.href = url
  link.download = ''
  link.style.display = 'none'
  document.body.appendChild(link)
  link.click()
  document.body.removeChild(link)
}
