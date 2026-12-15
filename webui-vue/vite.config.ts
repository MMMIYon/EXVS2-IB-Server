import fs from 'node:fs'
import path from 'node:path'
import { fileURLToPath, URL } from 'node:url'
import { defineConfig, type Plugin } from 'vite'
import vue from '@vitejs/plugin-vue'

const BACKEND_TARGET = process.env.VITE_API_TARGET || 'http://127.0.0.1:28080'

/**
 * 生产构建到 Server-Infinite/wwwroot 时仅清理 vue-assets/ 下的旧 hash 产物，
 * 保留 wwwroot 下的 images/、css/、assets/、data/ 等静态资源。
 */
function cleanServerVueAssets(isServerBuild: boolean): Plugin {
  return {
    name: 'clean-server-vue-assets',
    buildStart() {
      if (!isServerBuild) return
      const assetsDir = fileURLToPath(new URL('../Server-Infinite/wwwroot/vue-assets', import.meta.url))
      if (fs.existsSync(assetsDir)) {
        for (const entry of fs.readdirSync(assetsDir)) {
          fs.rmSync(path.join(assetsDir, entry), { recursive: true, force: true })
        }
      }
    },
  }
}

export default defineConfig(({ mode }) => {
  const isServerBuild = mode === 'server'

  return {
    plugins: [
      cleanServerVueAssets(isServerBuild),
      vue({
        template: {
          // 图片/资源均由 Server-Infinite/wwwroot 在运行时提供（/images/*、/assets/*），保持原路径不走打包解析
          transformAssetUrls: false,
        },
      }),
    ],
    resolve: {
      preserveSymlinks: true,
      alias: {
        '@': fileURLToPath(new URL('./src', import.meta.url)),
      },
    },
    server: {
      host: '127.0.0.1',
      port: 5173,
      strictPort: false,
      proxy: {
        '/ui': { target: BACKEND_TARGET, changeOrigin: true },
        '/images': { target: BACKEND_TARGET, changeOrigin: true },
        '/css': { target: BACKEND_TARGET, changeOrigin: true },
        '/assets': { target: BACKEND_TARGET, changeOrigin: true },
        '/data': { target: BACKEND_TARGET, changeOrigin: true },
      },
    },
    build: {
      outDir: isServerBuild ? '../Server-Infinite/wwwroot' : 'dist',
      emptyOutDir: !isServerBuild,
      assetsDir: 'vue-assets',
    },
  }
})
