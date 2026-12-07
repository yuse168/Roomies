# Bloom 1.5 変更時の材質調査（2026-12-07）

保存済み GameRoom / GameRoomUI から GUID の参照を再帰追跡。EmissionColor の最大 RGB が 0 より大きく 1.5 以下の材質を抽出。材質は変更していない。実画面・テクスチャの画素・シェーダー計算結果は未確認。

本編参照から見つかった Bloom Profile: Assets/Settings/DefaultVolumeProfile.asset, Assets/Settings/RoomiesRestyleVolume.asset, Assets/Settings/RoomiesRestyleVolumeMorning.asset, Assets/Settings/SampleSceneProfile.asset

## 発光が有効な本編参照材質（要確認）

| 材質 | HDR RGB | 最大値 | Emission Map |
| --- | --- | --- | --- |
| Assets/_Materials/Furniture/furn_vend_backlight.mat | 1.3396078, 1.3615686, 1.4 | 1.4 | none |
| Assets/_Materials/Furniture/furn_vend_card.mat | 0.4329412, 0.6588236, 1.2 | 1.2 | none |
| Assets/_Materials/Furniture/furn_vend_price.mat | 0.6, 0.6, 0.6 | 0.6 | Assets/_Art/Furniture/Textures/vend_price.png |
| Assets/_Materials/Templates/T_Emissive.mat | 1.0, 1.0, 1.0 | 1.0 | none |
| Assets/_Materials/Templates/Variants/Emissive/Town/town_block_windows_a.mat | 0.7, 0.595, 0.434 | 0.7 | Assets/_Art/Restyle/Textures/town_block_windows_a.png |
| Assets/_Materials/Templates/Variants/Emissive/Town/town_block_windows_b.mat | 0.7, 0.595, 0.434 | 0.7 | Assets/_Art/Restyle/Textures/town_block_windows_b.png |
| Assets/_Materials/Templates/Variants/Emissive/Town/town_home_window_dark.mat | 0.027500002, 0.0325, 0.05 | 0.05 | Assets/_Art/Restyle/Textures/town_home_window.png |
| Assets/_Materials/Templates/Variants/Emissive/Town/town_home_window_lit.mat | 0.8, 0.64000005, 0.44000003 | 0.8 | Assets/_Art/Restyle/Textures/town_home_window.png |
| Assets/_Materials/Templates/Variants/Emissive/Town/town_jail_frosted.mat | 0.36, 0.42000002, 0.48000002 | 0.48000002 | none |
| Assets/_Materials/Templates/Variants/Emissive/Town/town_shop_interior_lit.mat | 1.1, 0.94600004, 0.7260001 | 1.1 | Assets/_Art/Restyle/Textures/town_shop_interior.png |
| Assets/_Materials/Templates/Variants/Emissive/lamp_inner.mat | 1.4, 0.97142065, 0.49214578 | 1.4 | none |

max RGB は候補を拾う目安。Bloom は露出・色の輝度・描画面積・テクスチャ・ソフトニーにも依存するので、値だけで消えるとは断定できない。1未満も、露出や旧 threshold のソフトニー次第で影響するため含めた。

## その他の候補（本編参照未検出／発光キーワード無効）

| 材質 | 最大値 | 本編参照 | 発光キーワード |
| --- | --- | --- | --- |
| Assets/Resources/RoomiesArt/Materials/screen.mat | 0.3882353 | True | False |
| Assets/AllSkyFree/_AllSkyFreeDemoEnvironment/Materials/AllSkyDemoEnv_LightIllum.mat | 1.0 | False | True |
| Assets/AllSkyFree/_AllSkyFreeDemoEnvironment/Materials/AllSkyDemoEnv_MountainGlow.mat | 1.0 | False | True |
| Assets/_Materials/Furniture/furn_arcade_btn_blue.mat | 0.8 | False | True |
| Assets/_Materials/Furniture/furn_arcade_btn_red.mat | 0.8 | False | True |
| Assets/_Materials/Furniture/furn_arcade_btn_yellow.mat | 0.8 | False | True |
| Assets/_Materials/Furniture/furn_arcade_screen.mat | 1.3 | False | True |
| Assets/_Materials/Furniture/furn_term_screen.mat | 1.3 | False | True |
| Assets/_Materials/Restyle/binbou_aura.mat | 0.8944853 | False | True |
| Assets/_Materials/Restyle/glow_screen_green.mat | 0.09201757 | False | True |
| Assets/_Materials/Restyle/glow_screen_white.mat | 1.4206771 | False | True |
| Assets/_Materials/Restyle/glow_tv.mat | 0.9461358 | False | True |
| Assets/_Materials/Restyle/glow_tv_ground.mat | 0.21091963 | False | True |
| Assets/_Materials/Restyle/glow_tv_sky.mat | 0.56486666 | False | True |
| Assets/_Materials/Restyle/glow_water.mat | 0.7508546 | False | True |
| Assets/_Materials/Restyle/lamp_inner.mat | 1.4 | False | True |
| Assets/_Materials/Templates/Variants/Emissive/Town/town_bottle_amber.mat | 0.45 | False | True |
| Assets/_Materials/Templates/Variants/Emissive/Town/town_bottle_clear.mat | 0.5 | False | True |
| Assets/_Materials/Templates/Variants/Emissive/Town/town_bottle_green.mat | 0.3 | False | True |
| Assets/_Materials/Templates/Variants/Emissive/Town/town_bottle_red.mat | 0.35 | False | True |
| Assets/_Materials/Templates/Variants/Emissive/Town/town_casino_window_glow.mat | 0.8 | False | True |
| Assets/_Materials/Templates/Variants/Emissive/Town/town_poster_cards.mat | 1.4 | False | True |
| Assets/_Materials/Templates/Variants/Emissive/Town/town_poster_coins.mat | 1.4 | False | True |
| Assets/_Materials/Templates/Variants/Emissive/Town/town_poster_dice.mat | 1.4 | False | True |
| Assets/_Materials/Templates/Variants/Emissive/glow_screen_green.mat | 0.09201757 | False | True |
| Assets/_Materials/Templates/Variants/Emissive/glow_screen_white.mat | 1.4206771 | False | True |
| Assets/_Materials/Templates/Variants/Emissive/glow_tv.mat | 0.9461358 | False | True |
| Assets/_Materials/Templates/Variants/Emissive/glow_tv_ground.mat | 0.21091963 | False | True |
| Assets/_Materials/Templates/Variants/Emissive/glow_tv_sky.mat | 0.56486666 | False | True |
| Assets/TextMesh Pro/Examples & Extras/Resources/Fonts & Materials/Roboto-Bold SDF - HDRP Unlit.mat | 1.0 | False | False |
| Assets/TextMesh Pro/Examples & Extras/Resources/Fonts & Materials/Unity SDF - HDRP LIT - Bloom.mat | 1.0 | False | False |
| Assets/TextMesh Pro/Examples & Extras/Resources/Fonts & Materials/Unity SDF - HDRP LIT - Outline.mat | 1.0 | False | False |

実行時の Resources ロード・MaterialPropertyBlock・コードによる変更や、材質バリアントの継承値はこのテキスト抽出では完全に評価できない。別担当の撮影で最終確認する。
