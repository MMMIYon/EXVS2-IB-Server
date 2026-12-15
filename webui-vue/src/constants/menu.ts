export interface MenuEntry {
  icon: string
  to: string
  labelKey: string
  isTopPage?: boolean
}

/** 首页与悬浮菜单共用的菜单项定义（与 Blazor MenuDefinition.cs 保持 100% 一致） */
export const HOME_MENU_ENTRIES: MenuEntry[] = [
  { icon: 'result', to: '/Go/results', labelKey: 's_results' },
  { icon: 'setting', to: '/Go/basic', labelKey: 's_basic_info' },
  { icon: 'custom', to: '/Go/customize', labelKey: 's_customize' },
  { icon: 'profile', to: '/Go/profile', labelKey: 's_account' },
  { icon: 'setting', to: '/Go/gamepad', labelKey: 's_gamepad' },
  { icon: 'ranking', to: '/Ranking', labelKey: 's_ranking' },
  { icon: 'friend', to: '/Social', labelKey: 's_friend_group' },
  { icon: 'rootbattle', to: '/Go/routebattle', labelKey: 's_route_battle_menu' },
  { icon: 'p-lv', to: '/Go/leveldisplay', labelKey: 's_level_display' },
  { icon: 'result-cap', to: '/Go/screenshots', labelKey: 's_screenshots' },
  { icon: 'ms-type', to: '/MobileSuits', labelKey: 's_ms_fighting' },
]

export const TOP_PAGE_ENTRY: MenuEntry = {
  icon: 'to-top',
  to: '/',
  labelKey: 's_top_page',
  isTopPage: true,
}
