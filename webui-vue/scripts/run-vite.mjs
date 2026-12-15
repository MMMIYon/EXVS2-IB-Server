/**
 * Vite / Rollup 在项目路径包含 "#" 字符（如 F:\C#\...）时会将 "#" 误解析为 URL hash。
 * 本脚本在 Windows 且路径含 "#" 时，自动使用 subst 临时映射一个不含 "#" 的虚拟盘符来运行 Vite，
 * 退出时自动清理映射，避免影响原目录结构。
 */
import { spawnSync } from 'node:child_process'
import { existsSync } from 'node:fs'
import path from 'node:path'
import { fileURLToPath } from 'node:url'

const scriptDir = path.dirname(fileURLToPath(import.meta.url))
const projectDir = path.resolve(scriptDir, '..')
const repoRoot = path.resolve(projectDir, '..')
const viteArgs = process.argv.slice(2)

function runViteInDir(cwd) {
  const viteBin = path.join(cwd, 'node_modules', 'vite', 'bin', 'vite.js')
  const res = spawnSync(process.execPath, [viteBin, ...viteArgs], {
    cwd,
    stdio: 'inherit',
  })
  return res.status ?? 1
}

function findFreeDriveLetter() {
  const candidates = ['V', 'W', 'X', 'Y', 'Z', 'U', 'T', 'S']
  for (const letter of candidates) {
    if (!existsSync(`${letter}:\\`)) {
      return `${letter}:`
    }
  }
  return null
}

if (process.platform === 'win32' && projectDir.includes('#')) {
  const drive = findFreeDriveLetter()
  if (!drive) {
    console.error('[run-vite] No free drive letter available to work around "#" in path:', projectDir)
    process.exit(1)
  }

  const mount = spawnSync('subst', [drive, repoRoot], { stdio: 'pipe' })
  if (mount.status !== 0) {
    console.error('[run-vite] subst failed:', mount.stderr?.toString() || mount.stdout?.toString())
    process.exit(1)
  }

  const cleanup = () => {
    spawnSync('subst', [drive, '/D'], { stdio: 'ignore' })
  }

  process.on('SIGINT', () => {
    cleanup()
    process.exit(130)
  })
  process.on('SIGTERM', () => {
    cleanup()
    process.exit(143)
  })

  try {
    const mappedProjectDir = path.join(`${drive}\\`, path.basename(projectDir))
    const code = runViteInDir(mappedProjectDir)
    process.exitCode = code
  } finally {
    cleanup()
  }
} else {
  process.exitCode = runViteInDir(projectDir)
}
