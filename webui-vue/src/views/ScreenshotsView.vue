<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { useRouter } from 'vue-router'
import { cardApi, type GameScreenshot } from '@/api/card'
import { useAuthStore } from '@/stores/auth'
import { useToastStore } from '@/stores/toast'

const NO_DATA_IMG = '/assets/no_data-C9h60gAF.png'

const { t } = useI18n()
const router = useRouter()
const auth = useAuthStore()
const toast = useToastStore()

const loading = ref(true)
const deleting = ref(false)
const editMode = ref(false)
const images = ref<GameScreenshot[]>([])

const selectedIndex = ref<number | null>(null)
const showPreviewModal = ref(false)
const showDeleteModal = ref(false)

const slotCount = computed(() => Math.max(20, images.value.length))
const selectedImage = computed(() =>
  selectedIndex.value !== null && selectedIndex.value >= 1 && selectedIndex.value <= images.value.length
    ? images.value[selectedIndex.value - 1]
    : null,
)

function formatSavedAt(iso?: string): string {
  if (!iso) return ''
  const d = new Date(iso)
  if (Number.isNaN(d.getTime())) return iso
  const pad = (n: number) => String(n).padStart(2, '0')
  return `${d.getFullYear()}/${pad(d.getMonth() + 1)}/${pad(d.getDate())} ${pad(d.getHours())}:${pad(d.getMinutes())}`
}

function slotSrc(slot: number): string {
  return slot <= images.value.length ? images.value[slot - 1].url : NO_DATA_IMG
}

function slotDate(slot: number): string {
  return slot <= images.value.length ? formatSavedAt(images.value[slot - 1].savedAt) : ''
}

function onSlotClick(slot: number) {
  if (slot > images.value.length) return
  selectedIndex.value = slot
  if (editMode.value) {
    showDeleteModal.value = true
  } else {
    showPreviewModal.value = true
  }
}

async function load() {
  loading.value = true
  try {
    const card = await auth.loadCurrentCard()
    if (!card || card.cardId <= 0 || !auth.accessCode.trim()) {
      await router.replace('/SingularCardLogin')
      return
    }

    const res = await cardApi.listScreenshots({
      cardId: card.cardId,
      chipId: card.chipId,
      accessCode: auth.accessCode.trim(),
    })
    images.value = res?.images ?? []
  } catch (e) {
    toast.error(e instanceof Error ? e.message : String(e))
  } finally {
    loading.value = false
  }
}

async function handleDelete() {
  const target = selectedImage.value
  if (!target || !auth.profile || !auth.accessCode.trim() || deleting.value) return
  deleting.value = true
  try {
    const res = await cardApi.deleteScreenshot({
      cardId: auth.profile.cardId,
      chipId: auth.profile.chipId,
      accessCode: auth.accessCode.trim(),
      fileName: target.fileName,
    })
    if (res?.success) {
      showDeleteModal.value = false
      selectedIndex.value = null
      await load()
      toast.success(t('screenshots_delete_success'))
    } else {
      toast.error(t('screenshots_delete_failed'))
    }
  } catch (e) {
    toast.error(e instanceof Error ? e.message : t('screenshots_delete_failed'))
  } finally {
    deleting.value = false
  }
}

onMounted(load)
</script>

<template>
  <h2>
    <p class="header-title"><span class="category-icon2 result-cap"></span>{{ t('s_screenshots') }}</p>
  </h2>

  <div v-if="loading" class="box">
    <h3>
      <p class="col-stand fw-b">{{ t('screenshots_list_title') }}</p>
    </h3>
    <ul>
      <li class="item pa-m">Loading...</li>
    </ul>
  </div>

  <template v-else>
    <div class="box">
      <h3>
        <p class="col-stand fw-b">{{ t('screenshots_list_title') }}</p>
      </h3>
      <ul>
        <li class="item pa-m">
          <div class="ds-fx fx-va-b screenshots-toolbar">
            <div class="check-onoff screenshots-edit-switch">
              <label class="screenshots-switch-label">
                <span class="label-txt fz-m">{{ t('screenshots_edit_switch') }}</span>
                <input v-model="editMode" type="checkbox" />
                <span class="label"></span>
              </label>
            </div>
            <p class="fz-s ta-r screenshots-counter">
              <span id="lock-cnt" class="fz-m fw-b">{{ images.length }}</span>/{{ slotCount }}{{ t('screenshots_unit') }}
            </p>
          </div>
        </li>
        <li class="item pa-m">
          <div class="ds-fx fx-wrap">
            <div v-for="slot in slotCount" :key="slot" class="check-img capture-img-list">
              <label :class="{ 'slot-clickable': slot <= images.length }" @click.prevent="onSlotClick(slot)">
                <input type="checkbox" disabled />
                <div class="pa-s label fz-l fw-b frame-line-gray mx-auto">
                  <img class="lazy stage-s-img" :src="slotSrc(slot)" :alt="slotDate(slot)" loading="lazy" />
                  <p class="indent fz-ss mb-ss">{{ slotDate(slot) || '\u00A0' }}</p>
                </div>
              </label>
            </div>
          </div>
        </li>
      </ul>
    </div>

    <div class="box">
      <ul>
        <li class="item">
          <RouterLink to="/" class="left-arrow">
            <p class="fz-l fw-b col-stand pa-s">{{ t('s_back') }}</p>
          </RouterLink>
        </li>
      </ul>
    </div>

    <!-- 大图预览弹窗 -->
    <div
      v-if="showPreviewModal && selectedImage"
      class="screenshot-modal-backdrop"
      @click.self="showPreviewModal = false"
    >
      <div class="screenshot-preview-dialog">
        <img class="stage-img" :src="selectedImage.url" :alt="formatSavedAt(selectedImage.savedAt)" />
        <div class="screenshot-preview-actions">
          <a class="btn-base mr-ss" :href="selectedImage.url" download>{{ t('screenshots_download') }}</a>
          <button type="button" class="btn-base ml-ss" @click="showPreviewModal = false">{{ t('s_back') }}</button>
        </div>
      </div>
    </div>

    <!-- 删除确认弹窗（与 SnowUI 一致） -->
    <div
      v-if="showDeleteModal && selectedImage"
      class="screenshot-modal-backdrop"
      @click.self="!deleting && (showDeleteModal = false)"
    >
      <div class="box screenshot-delete-dialog">
        <h3>
          <p class="col-stand fw-b">{{ t('screenshots_delete_confirm') }}</p>
        </h3>
        <ul>
          <li class="item pa-m">
            <img class="stage-img" :src="selectedImage.url" :alt="formatSavedAt(selectedImage.savedAt)" />
          </li>
          <li class="item pa-m">
            <div class="ds-fx fx-va-b">
              <button
                type="button"
                class="btn-base denial mr-ss"
                :disabled="deleting"
                @click="handleDelete"
              >
                {{ deleting ? '...' : t('s_delete') }}
              </button>
              <button
                type="button"
                class="btn-base ml-ss"
                :disabled="deleting"
                @click="showDeleteModal = false"
              >
                {{ t('s_cancel') }}
              </button>
            </div>
          </li>
        </ul>
      </div>
    </div>
  </template>
</template>

<style scoped>
.screenshots-toolbar {
  align-items: center;
  justify-content: space-between;
  width: 100%;
}

.screenshots-edit-switch {
  width: auto;
}

.screenshots-edit-switch input + .label {
  width: 84px;
  flex: 0 0 84px;
}

.screenshots-switch-label {
  display: inline-flex;
  align-items: center;
  gap: 10px;
  cursor: pointer;
}

.screenshots-counter {
  margin-left: auto;
  white-space: nowrap;
}

.slot-clickable {
  cursor: pointer;
}

.screenshot-modal-backdrop {
  position: fixed;
  inset: 0;
  z-index: 1200;
  background: rgba(0, 0, 0, 0.78);
  display: flex;
  align-items: center;
  justify-content: center;
  padding: 16px;
}

.screenshot-preview-dialog {
  width: min(94vw, 720px);
  background: #ffffff;
  border-radius: 6px;
  padding: 10px;
  box-shadow: 0 8px 32px rgba(0, 0, 0, 0.65);
}

.screenshot-preview-dialog .stage-img {
  display: block;
  width: 100%;
  height: auto;
}

.screenshot-preview-actions {
  display: flex;
  margin-top: 10px;
}

.screenshot-delete-dialog {
  width: min(92vw, 480px);
  margin: 0;
}

.screenshot-delete-dialog .stage-img {
  display: block;
  width: 100%;
  height: auto;
}
</style>
