# りゅうさん向け：本編の見た目でエフェクトを作る

1. 自分の EffectsDemo（空の新規シーンでも可）を開く。
2. 上の `Roomies > Effects > Add Gameplay Look To Open Scene`、または Hierarchy の右クリック `Roomies > Gameplay Look` を押す。
3. 選択された `Roomies Gameplay Look` の `RoomiesLookPreview` で「時間帯」を **朝／夜** に切り替える。再生は不要。再生中も使える。
4. シーンを自分で保存する。配置は Undo で取り消せる。同じシーンでもう一度メニューを押すと既存のツールを選択し、増やさない。

「太陽」「環境光・空」「フォグ」は個別にオフにできる。オフ／コンポーネント無効化で、その項目は適用前の設定へ戻る。Global Volume の共有 Profile は本編の参照なので、Profile の中身はここから編集しないこと。
太陽にはそのシーンの有効な Directional Light を1つ使い、なければ子に Preview Sun を作る。追加のライトや別 Volume がある場合は見た目に重なるので、必要に応じて自分で無効化する。
複数シーンを同時に開く場合は、制作シーンを Active Scene にして使う。既存のゲーム進行スクリプトが時間帯を制御するシーンでは、その処理と競合するので制作シーンで使うのがおすすめ。

## Bloom で光らせる

エフェクトの HDR Color / マテリアルの Emission を Bloom の Threshold より明るくすると、周囲に光がにじむ。Threshold は共有 Profile の Bloom で確認する（チーム調整後は朝・夜とも 1.5）。色の明るさや面積でも結果は変わるので、見ながら調整する。
光らない場合は Game 用 Camera の URP「Post Processing」、HDR、Volume Mask（ツールの Layer は Default）を確認する。Scene ビューも Effects の Post Processing と Scene Lighting をオンにする。ツールはカメラ設定を変更しない。

## 本編との対応（2026-12-07 調査）

本編は DayManager の 0=朝、1=夜の2種類。昼・夕方の独立設定はない。
GameRoom の RoomTimeOfDayLighting が朝／夜の Volume の重みを切り替える。ツールは切り替え後の完成値を即時反映する（本編の1.5秒の補間や、町・室内固有のランプ配置は再現しない）。

| 設定 | 朝 | 夜 |
| --- | --- | --- |
| Profile | Assets/Settings/RoomiesRestyleVolumeMorning.asset | Assets/Settings/RoomiesRestyleVolume.asset |
| 空 | AllSkyFree/Epic_BlueSunset/Epic_BlueSunset.mat | AllSkyFree/Cold Night/Cold Night.mat |
| 太陽の色 RGB | 1, .94, .82 | .6, .72, 1 |
| 太陽の強さ | 1.2 | .25 |
| 環境光（Skybox） | .9 | .3 |
| 反射 | .7 | .35 |
| フォグ色 RGB | .62, .74, .88 | .04, .05, .12 |

太陽の向きは両方とも GameRoom の回転（Inspector 約50,-30,0）。フォグは両方とも有効、Linear、開始80・終了700（density .01）。
DayManager.cs の夜の初期値（太陽 .12／環境光 .5／反射 .45）より GameRoom のシリアライズ値（.25／.3／.35）を優先している。
プロファイルと空は共有アセット参照。照明数値は上記時点のスナップショットなので、本編のシーン設定を変更したら配置メニューの数値も更新する。

## 比較写真（別担当が実行）

メニューは `Roomies/Effects/Capture Bloom Before After`。batchmode の完全なメソッド名は `RoomiesBloomCapture.BatchCapture`（`-executeMethod RoomiesBloomCapture.BatchCapture -quit`）。同じプロジェクトを二重起動しないこと。
未保存シーンがあれば中止するので、自分で保存してから押す。保存済み GameRoom を開いて、朝／夜 × ネオン（現シーンに無ければ PC の LED）・カジノ・街・PC の4視点で撮る。
元のシーン構成へ戻し、撮影中の変更は保存しない。Profile と中の VolumeComponent はメモリ上で複製し、撮影用 threshold（朝は前1.1、夜は前1／後は両方1.5）だけを変える。

- `D:\Bonchan\Roomies_save_reports\bloom_compare_20261207\`：各1280×720の前後 PNG 16枚、左右比較2560×720 PNG 8枚、カメラ位置一覧。
- `D:\TK230088\Leica\brain\tmp_bloom_compare\`：長辺1600pxの左右比較 JPEG 8枚と、外部読み込みのない `index.html`。撮影成功時に作る。公開操作はしない。

今回のセッションでは Unity 操作・実撮影をしていないため、画角・実際の発光の差・撮影メニュー・Undo の実操作は別担当が確認する。PC の操作中 UI ではなくシーンにある待ち受け画面を撮る。

再生成コード `RoomiesRoomRestyleBuilder` と `RoomiesMaterialFinishBuilder.TimeOfDay` も threshold=1.5 に更新済み。見た目の再生成メニューを実行しても旧値（夜1／朝1.1）へ戻らない。比較撮影コードの旧値は Before 用として維持している。
