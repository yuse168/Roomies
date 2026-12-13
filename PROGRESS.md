## 2026/12/14 朝｜館の絵を Codex の本物に・BGM が頭に戻る不具合を直す（Claude「くろ」）

- 館：Codex の絵 7 枚（肖像画 2・風景画 2・壁紙・敷物・クモの巣）を取り込み、綺麗な館とボロい館を作り直した。元の絵は `ArtSource/Mansion/codex/`（`make_mansion_art.py` が最後に当てる。壁紙と敷物の凹凸・つや・破れた版もこの絵から作る）。
  ボロい館のクモの巣が壁の中に入って見えていなかった → 隅の 2 枚の壁に沿って貼るように直した。写真は kuro2 の `02_mansion_*`（前の写真は `02_before_codex/`）
- BGM：`GameMusic` の「同じ曲が鳴っているか」の見直しが、フェードの途中では古い方（止まっている方）を見ていたため、0.5 秒ごとの見直しで入ってくる途中の曲を毎回頭から鳴らし直していた（ホームで最初の 1 秒ほどがくり返し聞こえる・ゲーム中も頭に戻る）。
  鳴っている／入ってくる途中の曲なら鳴らし直さないようにし、フェードの途中で別の曲にするときは大きく鳴っている方を消していく側にした。曲 3 つは Streaming で読む（前は読み込みのときに全部ほどいていた）
- 確認（エディタ・Play Mode、ホスト 1 人）：ホームで menu の再生位置が 6→10→28→32 秒と進み、鳴っている曲は 1 つ。部屋に入って day が 0.2→12→24 秒と進み、鳴っている曲は 1 つ。コンパイル 0 エラー（EditMode テストの全件は省いた）
- 未確認：耳での聞こえ方、昼夜の切り替え・館への行き来の間の曲、2 人以上。家具の見た目の道具（furnbuild）をエディタに取り込ませるためだけに 1 回実行し、書き換わった家具 15 ファイルは控え（Temp/kuro/furnbuild2_backup）を取ってから元に戻した

## 2026/12/14 早朝｜art/open-views-20261119 と feat/effects を main にマージ（Claude、ゆせさんの依頼）

- art（a711b0c）→ effects（fd2e2b0）の順で --no-ff マージ。effects は art の途中（f51b196）から分かれていたので、effects 独自はりゅうさんの 4 コミット
- レイヤーがぶつかったので（両方が 8 番を使っていた）、8 = FurnitureSurface（家具）のまま、9 = LocalPlayerEffect（エフェクト）に移した（`ProjectSettings/TagManager.asset`）
- `PlayerStatusEffects` は名前（`NameToLayer`）で引くのでコードの直しはなし。Player.prefab のカメラの映す範囲は「全部から 9 番だけを除く」（119 → 4294966783）。7 番以上が映らなかったのを直した
- `MansionJobRulesTests.cs` は両方の書き方を art の形（内側の `Rules`）にそろえ、effects のメソッドが無いときの確かめを入れた。UTF-8 に
- effects の `ParticleRandomColor.cs`・`PlayerStatusEffects.cs`・`PlayerWalkEffects.cs` は Shift-JIS のまま（中身は触っていない）
- 確認（新しい clone、batchmode）：コンパイルのエラー 0（1 回目は shadergraph パッケージの一時的なエラー 2 件、2 回目以降は 0）／EditMode テストは時間がかかるのでアセットの読み込み中に止めた（未実施）。Play Mode も未確認

## 2026/12/14 未明｜館・宝箱・家具の運び方・持ち方・トラック・長い名前・衣装 B（Claude「くろ」、ゆせさんの 9 項目の依頼）

- 5 部屋の「怪しい館」の看板 → 壁のチラシ（Codex の絵。`JobFlyer.prefab` の `Visual/Placeholder`）。6 冷蔵庫の向き：扉が −Z の形なのに 180 度で置いていて、北の壁（約 0.2m 先）を向いていた → 0 度に（`RoomiesRoomFixes.FridgeYaw`）。コミット ed540ec
- 7・8 右下に手で持つ（ハンマー・宝箱。`CarryableObject.handHold`。見た目だけ持っている人の画面で毎フレーム手元に置く）／家具：毎フレームなめらかに動かし送るのは 1/30 秒ごと、家具の大きさの箱を飛ばして壁の手前で止める、置き先のプレビュー（半透明の家具と接地の印。置けない所は赤）、手を離した所から物理で落として止まったら固定（`NetworkFurniture`）。コミット cad0b84
- 9 トラックの荷台・運転台への当たりと、荷台の中の箱どうしの当たりでは値段を下げない（`CargoBed`。配達と館のトラック）。コミット 37e9d56
- 4 Steam の名前：同期を 32 → 128 バイト（日本語 32 文字が入る）、ロビー・みんなの稼ぎ・ゲームオーバーは自動で縮める（省略記号は最後の手段）。テストの上限も 125 バイトに。コミット 4fd0670
- 1 宝箱：クルミ材・鉄の帯・真鍮の角・鋲・錠・ビロードの内張り（形は `RoomiesMeshKit`、絵は `ArtSource/Treasure`）。コミット ff97e0e
- 2 館：綺麗な館（コンセプト 01、`MansionJob`）とボロい館（06 を元に 07、新しい `MansionJob_Ruined`）。吹き抜けの大広間・大階段・ギャラリー・応接間（暖炉）・書斎（本棚）・食堂・書き物部屋・奥の廊下（大時計）・塔・ポーチ・屋根・砂漠（メサ・サボテン・給水塔・柵）。
  ボロ版は破れた壁紙・板を打った窓（外と中）・床の穴・大広間の天井と屋根の穴（光が差す）・がれき・ゴミ袋の山・布をかぶせた家具・クモの巣・ほこり。
  お宝 5 種（青い花の壺・大皿・額の絵・金の馬・ゴミ袋）・トラック（古いピックアップ）・ゴミ捨て場・帰りのベルの見た目。着く場所を館の正面（z −22、館を向く）に、帰ると出発したときの向きに戻す（前は 0 度＝町の壁）。
  片付けバイトの板（館の種類・残り時間のバー・積荷・割った額・帰る人数・やることの案内。積荷が増えると音、残り 15 秒で赤と音）と到着の知らせ。光る物（窓・ろうそく・火）は Unlit（Lit の発光が出なかったため）。反射プローブは作ったときに写して保存。
  配置ツール `Roomies/Mansion/Art/1〜6`。コミット 086ed9c
- 3 衣装 B（いまの衣装は残す）：警察 B（白い帽子と市松の帯・蛍光ベストと POLICE・無線・笛・ベルト）、売人 B（中折れ帽・丸い色眼鏡・トレンチコート・金の鎖）。元のプレハブの Variant（`Police_OutfitB` / `Dealer_OutfitB`）。シーンの NPC はまだ置き替えていない。コミット 3d1a1b2
- 画像の依頼（Codex 向け）：`Roomies_review_20261214/kuro2/image_requests.md`（肖像画 2・風景画 2・あれば壁紙・敷物・クモの巣）。前後の写真は同じ kuro2 フォルダ
- 確認（エディタ・Play Mode、ホスト 1 人、見張り役つきの一時スクリプト）：ハンマーと宝箱の持ち方、家具のプレビュー・壁の手前で止まる・机の上に落ちる、トラックの荷台に落とすと 300→300（地面は 300→108）、
  館：到着の位置と向き・板の表示・荷台に投げ入れて積荷 300・ゴミ捨て場で +20・帰宅の位置と向き（123 度のまま）・ボロ版への行き来。荷台の上から前へ投げたとき（12/14 の途中の試しで 300→235）は、ボンネットに当たり判定が無く、荷物がすり抜けて地面に落ちて減っていた → ボンネットの当たり判定を足し、同じ投げ方で 300→300（ボンネットの上で止まる）。地面から荷台へ投げ入れて 積荷 +150・減りなし。確認の途中で、荷物を持った人が地面の下へ落ち、荷物ごと落ち続けたことがあった（y −113）。原因は、確認のために人を坂の当たり判定の中（y 0.3）へ移したため、薄い当たり判定（地面 0.4m・坂 0.1m）から下へ押し出されたこと。地面と坂の上を下向きに光線で調べて穴は無かったが、押し出されても抜けないよう地面を 4m・坂を 0.4m の厚さにした（上の面の高さは同じ）。同じ移し方で、人は坂の上に立ち、荷物は荷台に入った。EditMode 336 合格・失敗 3（♠ と、Library/PackageCache の UnitySkills のテスト 2 件。環境の物）・スキップ 2
- 未確認：2 人以上での同期（家具の動き・持ち方・館）、長い Steam 名の実際の表示、衣装 B を歩かせたときの付き方とシーンへの置き替え、肖像画などの本物の絵（Codex 待ち）、館の性能（頂点 約 25 万・明かり 14）
- 注意：館のメッシュは大きい（綺麗 27MB・ボロ 30MB、LFS）。セーブは毎回控え（save_backup5）から戻した。確認用の一時スクリプト（KuroTempDayCheck・KuroTempTestRun）は最後に外した

## 2026/12/13 深夜｜今日の収支のカードを不透明に（Claude）

- 不透明度 .97 でも、カードの後ろの共同口座の HUD の明るい文字（¥・あと〇日）が薄く透けていた（UI は線形の色で重なるため）。カードの面と合計の帯を不透明（1.0）にした
- `Roomies/UI/Rebuild Result And Morning Screens` で作り直して GameRoomUI を保存。Play Mode で同じ見本データを撮り直し、透けが無いことを確認（`kuro/12_after_result_black_final.png`。前の画像は `12_mid_black_final_alpha097_leak.png`）
- EditMode 339/341（♠ は以前から）。セーブは控えから戻した

## 2026/12/13 夜｜館の送迎受付（町の MansionOffice）の質感を作り直し（Claude、ゆせさんの追加の依頼）

- 怪しい夜のバイトの受付に：青緑のペンキがはがれた板張り（下に土はね・上にすす・釘から錆のすじ）、錆とこけの波板屋根と雨どい・たて樋、
  汚れたガラス 3 枚（1 枚は少し開く）越しに暗い事務所、「受」の管だけ切れかけたピンクのネオン「館 送迎受付」、窓の中の「営業中」、
  ほうろうの「片付けバイト」札、貼り紙（高収入・送迎あり 詮索無用・求ム片付け人・関係者以外立入禁止）、裸電球 2 つと弱い明かり 1 つ（影なし）、
  待合のベンチ・「送迎車のりば」の札・木箱
- 配置ツール `Roomies/Mansion/4 Build Town Office Visual`（`RoomiesMansionOfficeBuilder`）。触るのはプレハブの `Visual/Placeholder` だけ。
  ルートの当たり判定・NetworkObject・MansionOffice は変えていない。寸法はコードの数字（プレハブを手で直すと次の実行で消える）
- 絵は `python ArtSource/Mansion/make_office_art.py`（`Assets/_Art/Mansion/Office`。文字は M PLUS だけ）。マテリアルは `Assets/_Materials/Dispatch/Office`（URP Lit。看板は切り抜き＋発光、ガラスは透明）。
  メッシュは材料ごとに 1 つ（`OfficeMeshes.asset`、三角形 920）。前の焼いたメッシュ `MansionOffice_0〜8.asset` は参照が無くなったので消した（前のマテリアルは橋と共有なので残した）
- 軒は前の見た目（±2.24m）の内側（±2.22m）。ベンチ・木箱・札の柱の当たり判定は「Ignore Raycast」（歩くとぶつかるが、見ても受付の案内は出ない）
- 確認（エディタ・Play Mode、ホスト 1 人）：カウンターの前で「E 館へ出発 参加／取り消し」が出る → 参加 → 館へ移る（MansionJob のシーンが読み込まれ、自分が館の入口へ）→
  出口で帰る → 町の元の場所へ戻る（館のシーンは外れる）。例外なし。EditMode テスト 339/341（♠ は以前から）。写真は `D:/Bonchan/Roomies_review_20261213/kuro/13_*`
- 未確認：2 人以上での見え方、夜の写真はネオンを少し明るくする前のもの（最後の値では未撮影）、ゲームの中から歩いて近づいたときの当たり判定の感触

## 2026/12/13 夜｜今日の収支の発表と、次の日の朝の演出を作り直し（Claude、ゆせさんの指名）

- 収支：うちわけ（項目ごとの共同口座の増減）・ひとりずつ（その日の稼ぎ。自分の行に黄色いふち）・今日の合計を、1 行ずつカウントアップして出す。
  決めの瞬間は 黒字＝白い光・きらめき・光の輪・揺れ・「黒字！」の判子・当たりの音／赤字＝画面のふちが赤く・数字がガクッと沈む・「赤字…」の判子・外れの音／±0＝「とんとん」
- うちわけは `DayLedger`（サーバーだけが数える。`SharedMoneyManager` の入出金のたびに記録、日の始まりに 0）。家賃は発表のあとに払うので入れない。館のバイトは入金の理由が配達と同じなので、文脈の「館」で分ける。
  配る中身は `DayResultData`（D/C/P/T の行の文字）。合計は共同口座の増減（ひとりずつの稼ぎの合計とは一致しないことがある）
- 朝：夜の藍色に沈む・星・「1日目 おやすみなさい」→ 数字がめくれて「2日目」→ 下から朝焼けと朝日・鳥の声と朝の音・「あさ になりました」→ 幕が上がり、ゲームの空の夜明け（DayManager の dawn）が明るくなっていくのが見える。約 4.1 秒。
  鳥の声 `day/birds` は計算で作った（`ArtSource/Day/Audio/make_day_sfx.py`）。`day/morning` は演出中は朝日の瞬間に鳴らす
- 収支が消えていくのに重ねて夜を落とす（家賃の日は、家賃の画面が消えていくのに重ねる）。間に何もない時間を作らない
- ホストは Backspace でとばせる（`DayManager.HostSkipPresentation`。収支は最後の形にしてすぐ夜へ、日付が変わったあとなら朝へ）。全員の画面が RPC で同じに進む。秒数はサーバーとクライアントで同じ計算（`DayResultUI.DurationFor`）
- 中身はシーンに実体で置く：`Roomies/UI/Rebuild Result And Morning Screens`（GameRoom と GameRoomUI を開いて実行）。行は最大数ぶん置いて使う分だけ出す（前は実行時に行を作っていた）。
  絵は保存してある物だけ（`Assets/_Art/UI/Pc` の角丸、スロットの光の絵、`Assets/_Art/UI/Day` の空・朝日・輪。`ArtSource/Day/make_day_art.py`）。組み立ての道具は `DayScreenKit`（エディタ専用）
- 直したこと：はじめはカードが灰色に透けた。UI は線形の色で重なるので、不透明度 .9 の濃い面でも下の白いふちと後ろの HUD が透ける → .97 に
- 確認（エディタ・Play Mode、ホスト 1 人）：黒字（実際の流れ・4 人分の見本）・赤字・とばす・家賃の日（3→4 日目）を連続写真で確認。EditMode テスト 341 件中 339 合格・1 件は前からの ♠ の字形・1 件スキップ。
  写真は `D:/Bonchan/Roomies_review_20261213/kuro/12_*`
- 未確認：2 人以上での同時の進み方（クライアント側の画面）、音の聞こえ方（音は鳴らしたが耳では確かめていない）、とばしたあとに収支が消えるまでの一瞬の部屋の見え方（写真の取り方で 0.3 秒ほどずれる）、続きから始めた日のうちわけ（セーブに残さないので、読み込んだあとの分だけ）
- 注意：確認の最初の試しプレイで roomies_save.json を上書きした（21:53。前のセーブは 10 月の控えしか無い）。2 回目からは控えを取り、毎回戻した

## 2026/12/12｜提出前の見た目調整（チェック表 1〜7・9〜13・15）

- GameRoom に反映。再配置は Roomies/Art/Finish GameRoom Views（保存済みの GameRoom で実行。Roomies_ViewFinish を置き直し、ベッド等の見た目、照明、草、棚のメッシュを更新して保存する）。8 の反転文字・14 の生け垣は対象外。
- 夜の街灯・寝室の照明、窓枠とカーテン、床の輪染み、布団と枕、店の照明と接地影・棚と値札、店と自宅・町工場の足元、カジノの額、高架の継ぎ目を調整。操作位置・コライダー・通信の変更なし。
- 通常起動した Unity 6000.4.7f1 で作業。未保存変更なし（dirty=False）を確認。元の15視点と高架の寄りを D:/TK230088/roomies_review_astra_20261212/after/ に保存。全項目を画像で確認。Play Mode・通信・ビルドは未確認。
- 撮影用シーンの切り替え時に URP の ReflectionProbeManager と ZBinningJob で例外を記録した。撮影・確認用の一時スクリプトは削除。

## 2026/12/10 2時｜窓の部屋を反映して撮影（ゆせさん 01:21「閉じて操作してもいい」）

- エディタ（PID 24288、GameRoomUI）に CloseMainWindow だけ送り、10 秒で普通に閉じた（保存の確認は出なかった。強制終了なし）。Unity.exe 0・ロックなしを確かめてから、毎回同じ確認をして batchmode
- batchmode の入口 `RoomiesInteriorBatch`（HousesAndShops・PoliceStation・CaptureShots。中身はメニューと同じ）を足した
- `3 Houses And Shops`：窓 117 枚（家 102・町工場 10・配送 5）に部屋の絵 17 枚・手前の絵 8 枚。見た目の組み合わせ 83 種（いちばん多い組み合わせで 5 枚）。消灯は朝 52・夜 43 枚（描いた消灯の絵を使うのは朝 44・夜 36）。
  シェーダーのエラーなし。プレハブの差分は窓の 13 個の素材を M_Interior_Town にしただけ
- 警察署の絵の圧縮：1 px 足して 1256（4 の倍数）にしても、この Unity では 2 のべき乗でないとミップ付きの BC7 にならず RGBA32 のままだった（Texture2D を作る形でも、PNG の取り込みでも）。
  元の PNG を 1024・BC7・ミップあり・トライリニア＋異方性 8 で取り込む形にした（約 8MB → 約 1.4MB。範囲は比率なので変わらない）。途中で作った Packed/ と T_C_*.asset は、コミットしていないこと・どこからも参照されていないことを確かめて消した
- 撮影の 1 回目：消灯の絵の窓が真っ黒（消灯の絵の明るさは点灯の約 4%。光らせる強さ .35 では点灯の 2%）→ `_OffArtEmission` を 2.5 に（点灯の約 15%。素材とグラフの既定値）。
  上から見る場所がカジノの中、西と東が建物の中だった → 家の前の空いた所（z -22.5）へ動かした。2 回目で 9 か所 × 朝夜 = 18 枚
- 写真：`Roomies_save_reports/windows_variety_20261209/shots/`（PNG 18 枚と cameras.txt）。確認ページ `D:/TK230088/Leica/brain/tmp_roomies_windows_ingame/index.html`（JPEG 18 枚、合計 1.36MB）。ログは同じフォルダの logs/
- 写真で見えたこと：部屋・カーテン・ブラインド・子どもの絵・消灯の違いは出ている。奥の壁のずれは目立たなかった。家の正面は朝も日陰で暗い（町の明かりのまま）。
  1 階の居間と台所は 12/8 の平たい絵のままで、新しい写実寄りの絵と並ぶと調子が違う。夜は家の壁がほとんど見えず、窓だけが光る
- 未確認：Play Mode・2 人での見え方、エディタを開き直したときの表示、性能

## 2026/12/10｜窓の部屋の新しい絵を取り込み・撮影のメニュー（ゆせさん 00:43「部屋に実装して写真見せて」）

- Unity のエディタが開いていた（PID 24288、Temp/UnityLockfile あり）。Unity MCP は「接続が取り消された」のまま。batchmode は使わず、コードとアセットの準備まで
- 絵：Leica の写実寄りの絵（部屋 12 枚＋消灯 12 枚、1024×1024）を `Assets/_Art/Restyle/Interiors/D_*.png`、手前の透過の絵 8 枚を `Interiors/Overlays/O_*.png` に。
  PNG の取り込みは軽く（1024・ミップなし・ふつうの圧縮。配列を作るときにファイルから読むだけ）。ゲームで使うのは配列（1024・BC7・ミップあり。1 枚約 1.4MB）
- 奥の壁の範囲は back_wall_bounds.csv の概算（上から測った値を下が 0 に直した）。寝室だけ目で見て合っていた。ほかは撮った写真で確かめる
- 消灯：描いた消灯の絵の配列 `T_InteriorRoomsOff` を足した。消灯の絵がある部屋は絵をそのまま（`_OffArtEmission` .35 で弱く光らせる）、無い部屋（12/8 の 5 枚）は前のとおりシェーダーで暗くする
- 12/8 の版の素材（警察署など）：1254 の PNG をそのまま使っていて非圧縮（約 8MB）だったので、まわりに 1px ずつ足して 1256 にし BC7 にした `T_C_0〇_〇〇.asset`（約 2MB）に。
  奥の壁の範囲は足した分だけずらす。`1 Build Materials` か `2 Police Station` を押したときに替わる
- 撮影：`Roomies/Art/Interior/5 Capture Window Shots`（新しい `RoomiesInteriorShots`）。保存済みの GameRoom を開き、家の並び・町工場・配送の 9 か所を朝と夜で撮って、
  PNG を `Roomies_save_reports/windows_variety_20261209/shots/`、スマホのページ（JPEG と index.html）を `D:/TK230088/Leica/brain/tmp_roomies_windows_ingame/` に書く。撮ったあとシーンを開き直して変更を捨てる。保存していないシーンがあれば撮らない
- 押す順：`Roomies/Art/Interior/3 Houses And Shops` → `2 Police Station`（警察署の圧縮。任意）→ `5 Capture Window Shots`
- 確認：dotnet の csc で 3 つの Editor スクリプトのコンパイルエラー 0（プロジェクトの Assembly-CSharp などを参照）。fxc で hlsl の文法エラー 0
- 未確認：メニューを押していないので、配列・焼き込み・写真・確認ページはまだ無い。Unity での Shader Graph の読み込み、奥の壁の範囲の合い方、撮る場所が建物で隠れないか、夜の見え方

## 2026/12/09 夜｜町の窓の部屋を窓ごとに変える仕組み（ゆせさん 20:30「景色が同じすぎる・カーテンで差別化・電気の消えた部屋も」）

- 調べた結果：部屋の絵を使う窓 120 枚に絵 7 種。家の窓 102 枚は居間 46・台所 56。玄関の扉のガラス 11 枚と 1 階正面 11 枚が全部同じ居間、2 階より上の正面 26 枚のうち 24 枚が台所。
  配送の建物の 2 階の事務所の窓 4 枚のうち 2 枚が倉庫の絵。並べた図と数は `Roomies_save_reports/windows_variety_20261209/`（now_repetition.png・survey_windows_20261209.json。まとめたメッシュの YAML を外で読んだ）
- 新しいシェーダー `RoomiesInteriorVaried.shadergraph`（中は `RoomiesInteriorVaried.hlsl`）。12/8 の `RoomiesInterior` と警察署の素材は変えていない。
  部屋の絵は Texture2DArray（`T_InteriorRooms.asset`、1 枚 1024・BC7）。窓ごとに：何枚目の絵か・左右反転・手前の層（カーテン開き/片側/閉め・ブラインド・レース・すりガラスはシェーダーで描く。植木・ネコ・障子などは `T_InteriorOverlays` の絵）・消灯の乱数・場所（家/店/事務所/倉庫）
- 窓ごとの値はまとめたメッシュの窓の頂点の UV2・UV3 に焼く（`RoomiesInteriorVariety.cs`。種 20261209 で固定。同じ建物・同じ高さの隣と同じ部屋にしない）。素材は `M_Interior_Town` 1 つ
- 場所ごとの部屋：玄関＝玄関の中、1 階＝居間・食堂・和室・台所、2 階より上＝寝室・子ども部屋・書斎・若い人の部屋、屋根の小窓＝屋根裏、町工場＝店・作業場・バックヤード、配送＝事務所・休憩室・仕分け場・倉庫。
  絵が無い部屋は選ばない（いまは 12/8 の 5 枚だけで回る。2 階は居間と台所を半々に、配送の 2 階は事務所だけに）
- 消灯：素材の `_OffRatioDay`（家 .45・店 .1・事務所 .2・倉庫 .4）と `_OffRatioNight`（家 .3・店 .45・事務所 .65・倉庫 .7）。全体で朝 4 割・夜 3.5 割ほど。消灯の窓は発光 0・`_OffColor` で青っぽく暗く。
  朝夜は `RoomTimeOfDayLighting` が全体の値 `_RoomiesNightAmount` を配る（変わるときだけ。エディタでは 0 = 朝の割合）
- メニュー：`Roomies/Art/Interior/3 Houses And Shops` が新しい版になった（前の版は `ApplyOthersSingle` に残した）。押すのはゆせさんか Leica（エディタが開いているので batchmode なし・未実行）
- 新しい絵の依頼は `Roomies_save_reports/windows_variety_20261209/image_brief.md`（部屋 12 枚・手前の絵 8 枚）
- 確認：dotnet の csc で RoomiesInteriorVariety・RoomiesInteriorMapping・RoomTimeOfDayLighting のコンパイルエラー 0。fxc（ps_5_0）で hlsl の文法エラー 0（Shader Graph の宣言をまねた包みで）
- 未確認：Unity での Shader Graph の読み込み、メニューの実行、配列の作成、見た目（撮影なし）、夜の切り替え、性能。Unity MCP は接続が取り消されていて使えなかった

## 2026/12/09 17時｜漫画の吹き出し・遊び方のメーター・警察署の正面の窓（ゆせさん 16:52）

- エディタが開いているので batchmode は使わず、コードだけ直した。シーン・プレハブ・メッシュは、ゆせさんがメニューを押して直す（下）
- 吹き出し（`RoomiesIntroComicBuilder`・`RoomiesComicArt`）：しっぽを枠の上に重ね、しっぽの上の白い所で枠の下のふちを隠した（絵は版 tail2 で描き直す。GUID はそのまま）。
  同じ行の吹き出しの高さをそろえた（前は 1 つおきに 26 下げていた）。話す人の色の丸を枠の線の上から内側へ。→ `Roomies/Story/Build Intro Comic`
- メーター（`RoomiesTutorialBuilder`）：丸い絵（ふち 31px）を高さ 8 に伸ばしていたので端が横長のだ円になっていた。pixelsPerUnitMultiplier でふちを高さの半分に。
  → `Roomies/Tutorial/Fix Meter Ends In Open UI Scene`（メーターだけ直す。押したあと GameRoomUI を保存）。Build Tutorial UI も同じ値で作る
- 警察署の正面の窓：表（`JailStation`）を glass 無しに（`Facades` は glass が null ならガラスを置かない）。すでにまとめたメッシュからは
  `Roomies/Art/Interior/4 Police Front Windows See-Through` で正面の窓の板だけ外す（town_jail.asset を外で読んで、範囲に入るのは正面の 4 枚 48 三角形だけと確かめた）。横・裏・ほかの建物は変えない
- 確認：dotnet で Editor のコンパイルエラー 0。吹き出しとメーターは Unity の 9 スライスをまねた絵で前後を確かめた（`Roomies_save_reports/fix_20261209_ui/`）
- 未確認：エディタでの実際の見た目（メニュー未実行）、警察署の外から格子の奥の室内が見えるか、Play Mode

## 2026/12/09｜日本語の文字崩れを修正

- 原因：MainMenuSteam のタイトル・帯は MPLUSU-Black（静的8192、ClearDynamicDataOnBuild=0、Source=null、MultiAtlas=0、fallback空）だが、m_fontMaterial は LiberationSans の1024アトラスを参照。TMP の SetOutlineThickness が古い個別材質を再利用する。
- MPLUSU-Bold も静的。LogoSerif/Alt は動的・元フォント参照あり。ビルド resources.assets から MPLUSU の8192アトラスを抽出し、文字画像の同梱を確認。player_boot*.log にフォント欠落の警告なし。
- UITextOutline と UITheme の縁取り前に TMP の個別材質を同期。ビルド用シーン複製では全 TMP（非表示の説明カード・HUD・PC も対象）の不一致キャッシュを除去する。保存シーンと既存フォントYAMLは変更しない。
- 静的調査：MainMenuSteam の参照不一致2件。GameRoom は45 TMP/個別材質0、GameRoomUI は362 TMP/個別材質1。再ビルドは Roomies/Build/Windows Playtest（Game_fixed/Roomies.exe）。
- 確認：フォント座標からタイトル文を画像化し正常、既存ビルドのアトラスも正常。Unity は操作・起動・終了せず、batchmode不使用。コンパイル、Editor Play、修正ビルドの実表示は未確認。
- 文書との不一致：MenuThemer の概要コメントは「上半分にはUIを置かない」とあるが、現行のタイトル配置は上部。配置は現行コードに従い変更なし。
## 2026/12/09 16時｜ハンマーをピコピコハンマーの見た目に（ゆせさん 15:59「もっとポップなおっきいピコピコハンマーみたいな見た目にして」）

- 形：`ArtSource/Hammer/blender/build_hammer.py` を作り直し（金づちの版は 16941f1）。輪郭を回した形で、白い蛇腹の円柱（山 8 つ）・赤いカップと黄色の輪・少しふくらんだ赤い打つ面、
  青い太い持ち手・黄色のゴムの握り（みぞ付き）・赤い端の玉。全長 0.6m、頭は横 34cm・太さ 12cm。Blender 6,483 頂点（Unity 9,893）・12,766 三角形・材質 5 枠
- 頭の太さは当たり判定の箱の高さ（12cm）で決まる。箱は変えず、収まるいちばん大きな太さにした（判定を大きくするかはゆせさん待ち）
- 材質：テンプレの子のプラスチック 4 色（赤・黄・白・青）とゴム（黄）。`Templates/Variants/{Plastic,Rubber}/Props/piko_*`。金づちの材質 4 つは消した
- Unity：`Roomies/Hammer/3 Rebuild Look` で Visual の中だけ入れ替え（Unity.exe とロックが無いのを確かめて batchmode）。当たり判定・ルート・スクリプト・シーンは変えていない
- 確認：床に置いた・持った（1 人称）・振った・横からの写真を `Roomies_save_reports/hammer_art_20261209/`（金づちの版は `claw/`）。EditMode 312 件中 310 成功・既知の ♠ 1 件失敗・1 スキップ
- 未確認：Play Mode で実際に拾って振る見た目・2 人・夜

## 2026/12/09｜ハンマーの見た目を完成品の形に（ゆせさん 15:23「ハンマーローポリすぎない？」）

- 形：`ArtSource/Hammer/blender/build_hammer.py`（Blender 5.3 をコマンドで。家具の道具 `furniture_common.py` を使い、書き出しの設定も同じ）→ `hammer.blend` と `Assets/_Art/Props/Hammer/hammer.fbx`。
  家にある釘抜き付きの金づち：だ円で首が細く握りが太い木の持ち手、赤く塗った端とひもの穴、八角の首と面取りした丸い打つ面、二股に曲がる釘抜き、上の面の木口とくさび。
  全長 54cm（実物大で作って 1.3 倍。持つと 2m 先に浮かぶため）。3,947 頂点（Unity では 5,792）・7,858 三角形・材質 4 枠
- Unity：`Roomies/Hammer/3 Rebuild Look`（`RoomiesHammerBuilder`）が `Visual` の中だけを入れ替える（`Placeholder` を消して子 `Model`）。`1 Build Prefab` も同じ形を置く。
  材質は部屋・家具と同じテンプレの子（`Templates/Variants/{Wood,PaintedMetal,Metal}/Props/hammer_*`）。当たり判定・ルート・PlayHammer・CarryableObject・ネットワークは変えていない。シーンは変えていない
- 形は当たり判定の箱の中（底は箱の底と同じ高さ）。寝かせた向きのまま持つ（持つ向き・振る処理は前のまま）
- 確認：Unity.exe・ロックファイルが無いことを毎回確かめて batchmode。床に置いた状態・手に持った状態（1 人称・振りの途中と頂点・横から）の写真を `Roomies_save_reports/hammer_art_20261209/`（Blender の絵も同じ所）。
  EditMode 312 件中 310 成功・既知の ♠ 1 件失敗・1 スキップ。撮影用の一時コードはレポートのフォルダへ移した
- 未確認：Play Mode で実際に拾って振る見た目・2 人での見え方・夜の明るさ

## 2026-12-09 起動と家具設置の確認

- 元ビルドは MainMenuSteam 読込時に level1 破損でクラッシュ。UI 演出3種類の不正なシーン内スクリプト参照を独立スクリプトに修正し、再ビルドで欠落警告が消えた。
- 修正版は25秒稼働し SteamAPI 初期化成功、ログに例外・破損なし。画面画像は他アプリのダイアログに覆われ、タイトル目視未確認。起動プロセスはパスと PID の両方を照合して終了。
- 家具12種のプレハブは Default。Default 上の購入家具のコライダーのみを設置面に加えた。購入・配送・床・家具上の実操作と2人接続は未確認。
- EditMode 310成功、既知の ♠ 1失敗、1スキップ。旧ZIPを残し修正版ZIPを作成。

## 2026-12-09 試遊ビルドと家具調査

- ハンマーを E でも持ち離しできるよう修正。家具の購入・配送・配置は実操作未確認。設置面検索は FurnitureSurface のみ。
- Windows 64bit 非 Development ビルド成功、App ID 480 を同梱。タイトル実行は Computer Use の自動承認拒否で未確認。Steam 2 人接続も未確認。
- GameRoomUI の欠落スクリプト警告あり。配布 ZIP とログ・配置画像は Roomies_save_reports/hammer_20261209 と Roomies_builds/playtest_20261209 に保存。
- 全 EditMode は変更前に 310 成功、既知の ♠ 1 失敗、1 スキップ。ビルド向けコード変更後の全テストと Play Mode は未確認。

## 2026-12-09 ハンマー（配置段階）

- Visual/Placeholder を差し替え可能なプレハブと配置メニューを作り、GameRoom の床に 1 本配置。編集時の配置画像を hammer_20261209 に保存。
- 全 EditMode 312 件中 310 成功、既知の ♠ 字形 1 件失敗、1 件スキップ。持って振る画像と Play Mode・2 人の動作は未確認。

## 2026-12-09 ハンマー（コード段階）

- 持ち運び中のクリック、サーバー判定、押し出しと間隔を追加。プレハブとシーン配置は未着手。
- EditMode の範囲・間隔テスト 2 件成功。実際の操作と複数人の同期は未確認。

## 2026/12/08｜店員の目と、窓の部屋の絵の質（ゆせさん 18:17）

- 店員の目（dced9db）：頭が上ほど細いので、立てた目の上半分が体に沈んでいた。目・ほっぺ・ボタンを面の傾きに合わせて倒し、4mm 浮かせて厚みを足した。カジノとコンビニの両方を撮影。
- 窓の絵（47742d5）：1254 の絵が「近い 2 のべき乗」で 1024 に縮み、普通の圧縮・バイリニア・異方性なしだった。元の大きさ・高品質の圧縮・トライリニア＋異方性 8 に。シェーダーは絵の上の変わり方でミップを選ぶ（面の境目だけ窓の UV）。batchmode では RGBA32 で読まれた（ビルドでの圧縮の形は未確認）。
- 絵そのものは描き込みが少ない（受付は壁が広く空いている）。警察署の 2 枚は別の Codex が作り直し中で、届いたら差し替える。前後は design_20261208/index.html。Play Mode 未確認。

## 2026/12/08｜#13 葉・草のカードと #12 窓の部屋（interior mapping）

- Codex の画像 11 枚（葉 2・草 2・部屋 7）を取り込み。絵は加工せず、Max Size 1024・余白は UV・奥の壁の範囲は素材の値で合わせた。Unity.exe 不在を毎回確認して batchmode。前後の写真は design_20261208/index.html に追加。
- #13（32f402c）：小物の鉢の丸い葉を葉のカード（プレハブの子。焼いたメッシュに入れると UV が消えるため）に。警察署ロビーと家の玄関・階段の鉢は、まとめたメッシュから丸い円柱の葉を外し、ふちの輪（土より 3.5cm 高い）と葉のカードを置いた。花壇 8 つに草のカード。素材は Roomies/Foliage Lit。配置ツール Roomies/Nature/6 Pot Plants To Cards、元の配置ツール（JailStation・MainHouseParts・Garden）もそろえた。
- #12（1d8d491・c42e63a）：Shader Graph RoomiesInterior（Custom Function の RoomiesInterior.hlsl）。警察署（明るい窓＝受付、暗い窓＝事務室）で試してから、町の家（居間・台所）・店の並び（店・事務所・配送の建物の倉庫）へ広げた。カジノ・コンビニ・メインの家は本物の室内なので替えない。配置ツール Roomies/Art/Interior/1〜3。警察署の表は町の素材のキー interior_〇〇 にした。
- 未確認：Play Mode、夜の明るさ、遠くの葉の見え方と風、描画負荷。家と店の並びは表のキーを替えていない（まとめたメッシュの素材だけ替えたので、9 Combine や Material Templates をかけ直したら 3 Houses And Shops を実行し直す）。配送の建物は区画のまとめ方の都合で、窓の一部が「店」の絵になる。

## 2026/12/08｜デザイン側の直し（#5・#2仕上げ・#13の土）。#13のカードと#12は画像待ち

- Unity.exe 不在を確認して batchmode で作業（毎回起動前に確認）。前後の写真と比較ページは Roomies_save_reports/design_20261208/（index.html）。撮影用コード RoomiesDesignCapture はレポート側へ退避。
- #5 店員（3ccd0f8）：体の縦の線を曲線で細かく、40角。蝶ネクタイを厚み・くびれのある羽と丸い結び目に。目・ほっぺ・ボタンを体に沿った丸い粒に。カジノとコンビニは同じ形（色だけ別）。メニュー Roomies/Casino/Rebuild Clerk Shapes。
- #2 仕上げ（1d8e0c8）：警察の扉を元の扉の見た目（窓とカーテン・取っ手）で Pivot_Door/Visual の形に。外壁の動かない扉の板は表を Kind.Doorway にし、まとめたメッシュからも外した。Codex の仮の青い板（PoliceDoor backing）を外し、開けると中が見える。ゲートと集荷シュートは決まりの形のプレハブ（DeliveryGate・DeliveryChute）にして置き直し（トラックの gatePivot・受け台の当たり判定・箱の出る位置は前と同じ）。鍵メニューは家賃画面と同じ作りに。Codex 版は GraphicRaycaster が無くボタンを押せなかったので付けた。
- #13 土（14fcbe9）：花壇8つをふち4本＋ふちより4cm低い土に。庭の木と鉢を土の上へ。小物の鉢のふちを輪にし、土を3cm下げた。鉢の焼き直しで ColorMat が4素材のつやを戻したので、控え（materials_before_revert.diff）を取って戻し、ColorMat を呼ばない形に直した。
- 未確認：Play Mode（扉の開け閉め・ゲートの上下・箱の落下・鍵メニューのクリック）、複数人。草・枝のアルファカード（#13）と窓の室内（#12）は画像生成待ちで未着手。
- 文書とコードの食い違い：AGENTS.md は「まとめたメッシュは手で直さない」だが、既存コード（Codex の #8）と今回の扉は、まとめたメッシュの三角形を道具で外している。ゲームUIのシーンには UITheme が作った絵と UIButtonJuice のスクリプトが埋め込まれている（前からある形に合わせた）。

## 2026/12/08｜既存ベッド5台の回転反映・撮影確認

- Get-CimInstanceでUnity.exe不在を確認。GameRoomのgit diff --binaryと原本をfix_20261208へ退避。既存Bed 1〜5のlocalRotation.yだけ0.7071068→-0.7071068（Yaw90→-90）。5行のみ変更を照合。
- batchmode撮影は終了コード0。beds_before.png / beds_after.pngで5台の頭板と枕が壁側になったことを目視確認。撮影用コードはレポート側へ退避、シーン保存なし。
- 文字はOverlay・PixelPerfect無効・PC RenderScale1・MSAA無効、ExtraPadding無効、AtlasPadding5、SDF101pt/8192/Bilinear、Sharpness/Outline/Underlay関連値0。カードは1.2度傾斜・表示時scale .92→1。12/7控えは別の2フォント。原因未確定のため文字設定変更なし。
- 説明2枚目は撮影中のみCamera Canvasへ切替えてtutorial_current_camera_capture.pngに保存。実際のOverlay/PlayModeと同一条件ではなく、文字改善は未確認。詳細・候補はfix_20261208/report.txt。

## 2026/12/08｜ベッド配置角度の修正・文字調査（未完了）

- RoomiesSleepBuilder.BedYaw を90から-90へ変更。頭側+Zを西壁の-Xへ向ける。既存5台はシーン保存前のエディタ未保存確認ができないため未反映。既存名をスキップする配置ツールの再実行だけでは既存台は直らない。
- 説明カードはTutorialGuide / RoomiesTutorialBuilder、GameRoomUIのOverlay Canvas。MPLUSU-Black SDFは8192四方・101pt・SDF(4165)・Bilinear、OutlineWidth/Softness/Sharpness=0。文字原因は未確定、フォント未変更。OverlayなのでBloomの直接適用はない。
- Unityのウィンドウ・プロセスを検出できず、画面・コンソール・Play Mode未確認。batchmode起動なし、シーン変更なし。提供画像をRoomies_save_reports/fix_20261208/before_*_supplied.pngに保存。修正後画像なし。
- 文書とコードの不一致：AGENTS.mdはUIThemeをエディタ用とするがUITheme冒頭コメントはランタイム生成用と記載。今回そこは変更なし。

## 2026/12/07｜発光材質の調整

- Bloom 1.5を維持。指定8材質のEmission RGBを1.6倍、alphaは維持。除外3材質は変更なし。控えと前後表はRoomies_save_reports/emission_backup_20261207とemission_changes_20261207.md。
- 材質だけを単独コミット。既存未コミット変更のstatus一致を確認。
- 比較撮影はRestoreSceneManagerSetup例外で失敗。材質変更前に撮影が開始したため出力画像は調整後の検証には使用しない。にじみの目視は未確認。

## 2026/12/07｜Bloom前後の撮影とオフライン比較ページ

- ユーザーから指定された RoomiesBloomCapture.BatchCapture を Unity 6000.4.7f1 の描画ありbatchmodeで実行（PID 56480、-nographics は付けない）。画面付きUnityは開き直していない。
- 朝・夜各4視点（ネオン、カジノ、通り、PC）の前後16画像・比較8画像PNG、8組のJPEG（1600×450）を保存。D:/Bonchan/Roomies_save_reports/bloom_compare_20261207/ に原本・cameras.txt・capture-unity.log。
- 比較ページ D:/TK230088/Leica/brain/tmp_bloom_compare/index.html を作成。JPEG合計838,292 bytes、朝1.1/夜1.0→1.5の表示、狭い画面では前後を縦並び。外部依存なし。390pxと1440px幅の画像表示を確認し、スクリーンショットをcaptureフォルダへ保存。時間帯フィルターのブラウザー自動クリックはツールの待機タイムアウトで未確認。公開はしていない。
- ローカルfile URLは禁止されていたため、127.0.0.1だけの一時サーバーで表示を確認し、確認後にサーバーを正常終了。確認用タブは保持指定していない（自動後片付け対象）。
- 撮影直前と直後の11シーン/プロファイル全ファイルのSHA256が一致し、git statusも完全一致。hashes-before.json / hashes-after.json / verification.json / git-status-before.txt / git-status-after.txt を保存。現在シーン・プロファイルのgit差分なし。
- 撮影自体とページ出力は成功ログあり。ただしfinallyの初期シーン復帰で ArgumentException: Invalid SceneManagerSetup: No loaded scene found. One active scene is required. Number of active scenes: 0（RoomiesBloomCapture.cs:138）。初期シーンが無いbatchmodeでRestoreSceneManagerSetupを呼ぶため。画像保存後の終了処理だけでコード1となった。担当のソースは変更せず、このエラーを隠さず報告する。
- 今回のシーン/prefabコミットは27b8ea6（pushなし）。追加のコード・設定・テスト参照修正・PROGRESSは「シーンとprefabだけ」の指定に従い未コミット。全EditMode結果は前記の306通過・1失敗（既存♠字形不足）・1スキップ。複数人Steamプレイは未確認。

## 2026/12/07｜Unityを終了し6メニュー配置・全EditModeを実行

- Unity.exe の CommandLine で D:/Bonchan/Roomies_save を開いた PID 23800 を確認。CloseMainWindow() の要求だけで正常終了（強制終了なし）。Unity 6000.4.7f1 の batchmode で実行し、画面付きエディタは再起動していない。
- 新規 RoomiesBatchSetup.RunAll は各メニューを ExecuteMenuItem で呼び、必要なシーンを EditorSceneManager で開いて保存し、生成物・参照を検証。館1→GameRoom入口2→GameRoomUI表示3→配達事故4→PC購入後表示4→MainMenuSteam友達の始め方が最終全てPASS。館は20品・ゴミ4個、必須参照あり。
- 初回は未保存の空シーンから館をAdditive生成しようとして館1だけ失敗。入口を保存済みGameRoomから開始する形に修正して再実行、6件PASS。初回も attempt-1 に保存している。
- Unityコンパイル・NGO IL処理通過。前任 MansionJobRulesTests は asmdef から Assembly-CSharp を直接参照していたため、既存のテスト規約どおりリフレクションへ変更（期待値は変更なし）。
- 全EditMode: 308件中306通過・1失敗・1スキップ。館3件は通過。失敗は RoomiesCasinoTests.CasinoTextsHaveTheirGlyphs：MPLUSU-Black SDF で ♠ が見つからない（フォールバック表は空、既存フォントの問題。フォントの修正は今回行わない）。スキップは UnitySkills の Cinemachine 未導入分岐テスト：導入済みなので対象外。
- 詳細ログ・メニュー別結果・NUnit XML・事前控え: D:/Bonchan/Roomies_save_reports/batch_setup_20261207/。テストXMLは editmode-results.xml。初回UI配置前のシーン控えは before/。
- ユーザー指定の「シーンとprefabだけ」を守り、今回の4シーン・館prefab・付随metaだけをコミット。既存の Player.prefab / casino_window_glass.mat や撮影担当の変更は対象外。batch入口・館テスト参照修正・PROGRESS・生成されたBuild Settings/NetworkPrefabs等の設定やimport更新はローカルに残し、今回のアセットコミットへ含めない。GameRoom保存によるライトNearPlaneのUnity正規化2箇所を含む。
- 撮影（Bloom前後）は別担当のメソッド名の連絡待ち。まだ撮影を実行していない。複数人Steam実プレイ・生成シーンの画面目視は未確認。
- 今回見つけた既存文書/コードの食い違い：テストの既存方式・コメントは本体をリフレクション参照するが、旧館テストだけ直接参照していたため修正。前回記録の既存操作チップ実行時生成とAGENTS規約の差異は未変更。

## 2026/12/07｜Effects 制作用 Look Preview・Bloom 比較
- 朝夜の共有Profileと照明プレビュー、任意シーン配置・Undo、比較撮影コードを追加。控え後に本編参照4プロファイルと再生成2コードのthresholdだけ1.5へ統一、材質候補一覧を記録。両csprojビルド確認／Unity操作・撮影・Undo目視は未実施。

## 2026/12/07｜館の片付けバイト：仮館の配置メニューと確認手順

- `Roomies/Mansion/1 Create Mansion Scene` → GameRoom で `2 Place Job Flyer In Open Scene` → GameRoomUI を追加で開いて `3 Build Status In Open UI Scene`。2・3 の後に各シーンを保存。1 は館・20品・トラック・捨て場・帰還ベルの prefab と新シーンを作り、Build Settings へ追加してから館を閉じる。既存の館・配置済み入口・UIは再生成しない。
- 移動中だけ GameInputBlock を通して操作を停止。投票後に家具を持った場合も出発時に解除し、帰宅確認は保存した町の位置との距離で判定（館の位置に依存しない）。NetworkFurniture にサーバー用の解除を追加。
- 詳細・数値・2人以上での受入確認は `Docs/mansion_job_setup.md`。Clean / Ruined の選択データとシーンの差替点、途中終了時の扱いも記録。
- 確認: 最終の両アセンブリ dotnet build エラー0・既存警告16。生成csprojに未収録の新規ファイルは一時 targets で補った（本体未変更）。前任の純C# NUnit計算テスト3本は独立した .NET runner で全通過。Unity EditModeランナー・NGO IL処理・配置メニュー・目視・複数人Steamは未確認。シーン・prefab・assetファイルはこの作業で直接書き換えていない。
- 規約と既存コードの不一致: AGENTS.md はUIThemeをエディタからだけ使用する方針だが、既存 PlayerInteract.Start は UITheme.BuildInteractChip で操作チップを実行時生成。既存の操作経路を踏襲し、この既存部分は未変更。新規UIはGameRoomUIへエディタ配置。

## 2026/12/07｜館の片付けバイト：ホスト主導のイベント本体

- 前任 e1c3f9d / 4415614 の MansionJobRules を使用。HomeAppliance の既存 E 操作で参加・取消。NGO の Additive 読込完了後に PlayerSpawnSync.ServerTeleport で全員移動。町と GameRoomUI、日付・口座・家具を残し、館の間は日付の時計を停止。
- 人数・残り時間・積荷・損傷・結果を NetworkVariable から全員へ表示。接続中の全員一致、途中参加・切断、読込失敗・タイムアウト中止、帰還してから館をアンロード。制限時間か帰還ベルの全員一致でホストが1回だけ入金。持ち中のお宝は対象外。家具を持った出発は不可。
- DeliveryItem に既存配達箱と独立した任意の初期価格（0含む）を追加。CarryableObject と既存の衝突減額・破損・値札を利用。ゴミは専用捨て場で少額報酬を貯め、帰還精算。
- GameBalance: mansionJobIntervalDays=3（朝だけ・同日1回）、mansionJobSeconds=300、mansionTrashReward=20、mansionJobKinds=[Clean,Ruined]。依頼日順でホストが種類を選び同期。JobFlyer の cleanScene / ruinedScene は両方 MansionJob（仮）で、後で別シーンに差替可。Clean=03.png（成金のゴミ屋敷マンション）、Ruined=07_boro_b.png（1番洋館のボロいB）。今回はアート未変更。
- 消化した依頼日を既存セーブ形式へ追加し、ロードし直した同日の再受注を防止。館の途中で終了した場合は町から再開（途中の館・未精算荷物は保存しない）。既存のセーブバージョンは維持。
- 控え: D:/Bonchan/Roomies_save_reports/mansion-backup-20261207。開始時の casino_window_glass.mat / Player.prefab 等の未コミット変更は触らず、コミット対象外。
- 確認: Assembly-CSharp と Assembly-CSharp-Editor の dotnet build がエラー0（既存警告16）。生成csprojには前任 MansionJobRules と今回の新規C#が未収録のため、プロジェクト外の一時 mansion-validation.targets の Compile で補って検証（csprojは未変更）。Unity再生成後の通常ビルド、NGO IL処理・配置メニュー実行・EditModeテスト・複数人Playは未確認。次の区切りで配置メニューと確認手順を記録。

## 2026/12/07繝ｻ迚・ｻ倥￠繝舌う繝医・險育ｮ暦ｼ井ｽ懈･ｭ騾比ｸｭ・・
- 蜿ょ刈閠・・蜩｡縺ｮ遒ｺ隱阪・≡鬘阪・蜉邂励・謳榊､ｱ縲・幕蛯ｬ譌･縺ｮ險育ｮ励ｒ `MansionJobRules` 縺ｫ霑ｽ蜉縺励・ditMode 繝・せ繝医ｒ逕ｨ諢上＠縺溘・- 繧､繝吶Φ繝域悽菴薙・壻ｿ｡縲√す繝ｼ繝ｳ遘ｻ蜍輔・・鄂ｮ繝｡繝九Η繝ｼ縲；ameBalance 縺ｨ縺ｮ謗･邯壹・譛ｪ螳溯｣・ゅユ繧ｹ繝亥ｮ溯｡後ｂ譛ｪ遒ｺ隱阪・# PROGRESS.md

- 2026/12/07 追記：結果行のプレハブ配置・batchmode入口を確認。EditMode は285件通過・1件失敗（CasinoTextsHaveTheirGlyphs：♠ のフォント不足、終わり方の差分とは無関係）・1件スキップ。
- 実際に遊んでの確認・写真は未確認（PC Use が Unity 操作を拒否）。既存フォントの未コミット変更は変更・コミット対象外。

## 2026/12/07｜④ 友達と始める手順を表示

- ロビーに「ホストが部屋を作る → 友達がSteamの招待から参加 → ホストが開始」と全員Steam起動・ログイン必須の短い案内。既存フォント・メニュー様式を使用。新規VCなし。
- ゆせさん実行待ち：MainMenuSteamで Roomies/UI/Add Friend Start Guide In Open Menu Scene。シーン未変更。案内文のEditModeテスト追加、画面付きUnity起動中のためテスト実行・実画面とSteam招待の通し確認は未実施。

## 2026/12/07｜③ 家具購入後の残高を表示

- 各家具カードに購入後の口座残高と家賃との差（不足・余り）を追加。購入不可は必要資金を表示。家具の効果は既存のFurnitureCatalog由来のEffectTextを維持（比較ページで有無未確認だが、元から表示あり）。
- ゆせさん実行待ち：GameRoomUIで Roomies/PC/4 Add Purchase Previews In Open UI Scene（既存カードを残して追加）。シーン未変更。残高・差額のEditModeテスト追加。画面付きUnity起動中のためテスト実行・レイアウトと実購入未確認。

## 2026/12/07｜② 配達事故を近くの人に表示

- 既存減額の実損額を0.6秒間隔で集約し、サーバーで18m以内のプレイヤーだけにRPC。既存の減額音と「ガシャッ / −¥」をHUDの固定4枠でその場に表示。箱の消滅後も短く残す。
- ゆせさん実行待ち：GameRoomUIで Roomies/Delivery/4 Build Damage Notices In Open UI Scene。シーン未変更。実損額のEditModeテスト追加、画面付きUnity起動中のためテスト実行・複数人の表示と音は未確認。

## 2026/12/07｜① 家賃HUDを補強

- 既存の口座カードの不足額を明記。支払い当日=1に合わせ日数を表示し、前夜・当日夜の開始時だけ既存 mining/warning と短い揺れ。シーン変更なし。
- EditModeに不足額・警告時刻のテストを追加。画面付きUnity起動中のためテスト実行・試聴・実プレイ未確認。比較ページでは不足額の有無が未確認だが、既存HUDには表示あり。

## 2026/12/07｜終わり方を R.E.P.O. 型に（家賃がだんだん急に上がる・結果画面に日数といちばん稼いだ人／使った人）

- 依頼（ゆせさん 12/7 15:57〜15:58 の決定。12/7 の洗い出しの 1 番）。クリア画面は作らない
- 家賃：`GameBalance.RentForCycle` に `rentGentleCycles`（3）と `rentIncreaseGrowth`（50）を足した。最初の 3 回（Day3・6・9：500・650・800）は前と同じ、
  4 回目から上がり幅が 200・250・300…と増える（Day12 1,000 → Day21 1,900 → Day30 3,250 → Day45 6,500）。`maxRent` は 0＝上限なしに変えた（前は 2,000 で止まっていた）。
  数字は `GameBalance.asset` で直せる
- 結果画面：`GameOverScreen` に「暮らした日数」「いちばん稼いだ人」「いちばん使った人」の行を足した。ホスト（`DayManager.ServerShowGameOver`）が数えて、
  同じ文字を全員へ RPC で配る（貧乏神ずもうのあとも同じ道）。同じ額なら「A・B」、だれも動かしていなければ「だれも稼がなかった」など
- 数え方：`PlayerEarning` にサーバーだけの `RunEarned`（入ってきた合計）・`RunSpent`（出ていった合計）。賭け・罰金・食費の割り勘は今までの SpendEarning で、
  家具・カジノの鍵・家具の使用料・冷蔵庫・コンビニの買い物は `PlayerEarning.ServerAddSpent` で数える。株の売り買い・家賃・夜イベントの請求は個人に数えない。
  ルーレットの賭け金の取り消しは稼ぎに数えない（`RefundSpent`）。「もう一度」で 0 に戻す。セーブにも残す（`SavedPlayerMoney.earned / spent`。古いセーブは 0 から）。
  選び方は `RunResult.PickTop`（Unity に触らない計算）
- 見た目：配置ツール `Roomies/UI/Add Results To Game Over Screen`（`GameOverScreenBuilder`）がプレハブ `GameOverScreen.prefab` の中だけを書き換える
  （シーンの画面はプレハブのインスタンスで、上書きはルートの位置だけなのでシーンは触らない）。カードは HUD の面の色（`UITheme.MenuInk`・縁 `MenuEdge`）と M PLUS U Black に、
  日数は `UITheme.Sun`、稼いだ人は Lime・使った人は Pink の帯
- テスト：`RoomiesBalanceTests` に家賃の上がり方（最初の 3 回が同じ・上がり幅が減らない・上限なし・桁あふれ・同梱の資産の値）と、いちばんの人の選び方（最大・同点・0・空・名前なし）を足した
- 確認：作業のときエディタが起動していなかった（Unity のプロセス・ロックファイルなし）。生成済みの .csproj を一時的に写して dotnet でビルド
  → ゲーム本体・Editor・テストの 3 つともコンパイルエラー 0。家賃の式と PickTop は Unity の外で同じ値を確かめた（全部一致）
- **未確認**：Unity でのコンパイル・EditMode テストの実行・配置ツールの実行（プレハブにはまだ結果の行が無い。行が無くても画面は前のまま出る）・
  Play Mode で 2 日遊ぶ確認・結果画面の写真。エディタを開いたら `Roomies/UI/Add Results To Game Over Screen` を 1 回実行して保存する

## 2026/12/06 18:13〜｜コインの縁の刻みを弱める（ほかはそのまま。GUID は前のまま）

- 依頼（ゆせさん 18:13「ちょっと周りのぼこぼこ強い」）
- `build_coin.py`：刻み 30 個・深さ 1.1mm → 36 個・0.55mm。歯 1 つの頂点を 4 → 6 にして山の角だけ小さく面取り（真上から見て円の輪郭が残る）。
  縁の上の面の内側と地は外側の半分の分割（平らな面なので見た目は同じ）。1,920 → 2,592 三角形
- 浮き彫り・縁の段差・色・テクスチャは前の版のまま
- 確認：Blender の絵だけ。Unity は今回の版も未確認（batchmode は使わない指示。前々回の版は読み込み確認済み）。push はゆせさんの OK 待ち

## 2026/12/06 18 時｜金色のコインにメリハリ（デフォルメの太さはそのまま、角を立てる。GUID は前のまま）

- 依頼（ゆせさん 18:06「なんか少し丸みがかかっててギザギザとか模様とかはメリハリつけて」）
- 形（`build_coin.py`）：縁の刻みを丸い 18 個 → 角ばった台形の歯 30 個（深さ 1.1mm）。面取りは 0.4mm に小さく、縁の上の面・側面・地との段差（1.8mm、ほぼ垂直）の境目は角。
  側面と面取りは平らな面で陰影を出す。1,728 → 1,920 三角形
- 模様（`make_coin_textures.py`）：王冠・星・点・宝石・輪の浮き彫りを、上の面が平らで側面が急な形に（ふっくらした断面をやめた。`BEVEL` 11px・強さ 14）。形の角の丸めも小さく
- 確認：Blender の絵（`ArtSource/Coin/preview/`）。**Unity は今回の版は未確認**（前回の版は batchmode で読み込み確認済み）。
  batchmode は D: の HDD で Leica 本体を数分止めたので、ゆせさんの指示で今回は動かしていない。.meta と GUID は変えていない
- 未確認：Unity での見た目と読み込み・ゲームの中で使う場面。push はゆせさんの OK 待ち

## 2026/12/06 夕方｜金色のコインをデフォルメ寄りに作り直し（同じファイルを差し替え。GUID は前のまま）

- 依頼（ゆせさん 17:45「リアル感はいいけどもう少しデフォルメっぽく」）
- 形（`build_coin.py`）：厚さ 6.4mm → 9mm。縁は太く丸く（地は半径の 75% まで）、刻みは細かい溝 48 本 → 大きく丸い刻み 18 個。面取りも大きく。1,536 → 1,728 三角形
- 模様（`make_coin_textures.py`）：スロットの絵から取るのをやめ、ここで太い形を描く。表は 3 つの山と玉の王冠（帯に宝石 3 つ）、裏は面取りした太い星と点 5 つ。
  唐草・細い点・地の筋は外した。浮き彫りは深く（ノーマルの強さ 6 → 16、ふっくらした断面）
- 色：金は明るく黄色寄り（1.00, 0.84, 0.30）。地は fx_coin の赤紫の中央値（0.44, 0.02, 0.12）。なめらかさは金 0.68・地 0.45 で映り込みを控えめに。テクスチャは前と同じ 1024px × 3 枚
- 確認：batchmode（一時スクリプト。確認後に消した）でエラーなし、プレハブのメッシュ 1,728 三角形・マテリアル・テクスチャの参照 OK。.meta は変わっていない。
  Blender と Unity の絵を撮り直した
- 未確認：開いたエディタでの見た目・ゲームの中で使う場面。push はゆせさんの OK 待ち

## 2026/12/06｜金色のコインの 3D モデル（Blender。シーン・既存のプレハブ・スクリプトは変えていない）

- 依頼（ゆせさん 17:06「３Dモデル作ったらプッシュしたらりゅうしんにおくって」）。りゅうしんさんがコインのモデルとテクスチャの場所を知りたがっていた。
  前からあるのはスロットの 2D の絵（`Assets/_Art/Casino/Slot/fx_coin.png`）と、まねきねこの円柱だけで、3D のコインは無かった
- 形：`ArtSource/Coin/blender/build_coin.py`（Blender 5.3 をコマンドで。家具と同じ書き出し設定）→ `coin.blend` と `Assets/_Art/Props/Coin/coin.fbx`。
  直径 5cm・厚さ 6.4mm、1,536 三角形。縁のギザギザ（溝 48 本）・面取り・盛り上がった縁と一段低い地は形で作る
- 絵：`ArtSource/Coin/make_coin_textures.py`（Pillow と numpy）→ 1024px の BaseColor・Normal・Metallic/Smoothness（R = 金属、A = なめらかさ）。
  表の王冠はスロットのコインの絵（codex の `slot_fx_coin.png`）の金の所を盛り上げたレリーフ、裏は星と点の輪（ここで描いた）
- Unity：`Assets/_Art/Props/Coin/` に `Coin.mat`（URP Lit）と `Coin.prefab`（ルートは足元、表は +Z、見た目は子の `Visual`。当たり判定なし）
- 確認：Blender で書き出した FBX を読み直して 1,536 三角形・UV あり。Cycles の絵 `ArtSource/Coin/preview/coin_front.png`・`coin_lineup.png`
- Unity：エディタが起動していなかったので、.meta・マテリアル・プレハブは手で書き、batchmode（一時的な確認スクリプト。確認後に消した）で確かめた。
  取り込みとコンパイルのエラーなし。プレハブのメッシュ（1,536 三角形・接線・UV あり）・マテリアル（URP Lit）・3 枚のテクスチャの参照は切れていない。
  Unity は .meta を書き換えなかった。メッシュの参照は FBX の .meta の `internalIDToNameTable`（43: 4300000 = coin）で固定している
- 未確認：開いたエディタでの見た目（batchmode のカメラで撮った絵だけ）・ゲームの中で使う場面（まだどこにも置いていない）

## 2026/12/05｜ショップの家具 12 品の見た目を作り直し（Blender。当たり判定・向き・効果はそのまま）

- 依頼（ゆせさん 05:23「家具ローポリじゃない？貯金箱とか自販機とか」）。調べると 12 品すべて Unity の箱・球・円柱を並べた物で、絵も無かった
- 形：`ArtSource/Furniture/blender/`（`furniture_common.py` が道具、`build_furniture.py` が貯金箱・自販機、`build_furniture_more.py` が残りの 10 品）。
  Blender 5.3 をコマンドで動かして `Assets/_Art/Furniture/Models/<id>.fbx` に書き出す。寸法と部品はコードの数字（直すときはコードを直して実行し直す）
  `blender.exe -b --factory-startup --python ArtSource/Furniture/blender/build_furniture.py -- <id …>`（id を省くと全部）。形の確認の絵は `preview.py`
- 絵：`ArtSource/Furniture/make_furniture_textures.py`（缶のラベル・自販機の看板と横の絵・値段・エナドリ缶・冷蔵庫の帯・アーケードの画面と看板・時計の文字盤・配達端末の画面・マット）。
  実在の商品名・ロゴ・ゲームのキャラは入れない（アーケードは架空の「STAR RUSH」、敵はオリジナルのくらげ）。外部の素材は使っていない
- Unity：`Roomies/Furniture/1 Rebuild Looks`（`RoomiesFurnitureArtBuilder`）が `Resources/RoomiesArt/Furniture/<id>.prefab` の見た目の子を入れ替える。
  大きさは前の見た目の箱（初回にプレハブの「Fit box (editor)」に覚える）に収める。材質は材質の枠の名前（fx_〇〇）→ 表（`MatFor`）で、
  部屋と同じテンプレの子（`Templates/Variants/<型>/Furniture/`）か、絵を貼った URP Lit（`Assets/_Materials/Furniture/`）。新しい枠の名前を使うときは表に足す
- 当たり判定・置いたときの向き・家具の効果（NetworkFurniture・カタログ）は変えていない。プレハブのルートと当たり判定には触れていない
- 時計：まとめた部品の回転がメッシュに残って寝てしまう不具合 → まとめたあとに変形を確定（`finish`）。文字盤は正面から貼る UV
- 頂点（Unity）：自販機 15,688・ベッド 11,488・貯金箱 11,414・ミラーボール 9,061・配達端末 8,154・冷蔵庫 6,756・まねきねこ 5,502・アーケード 5,140・トランポリン 4,880・コーヒー 4,646・時計 1,762・マット 772
- 確認：開いているエディタで作り直し → 同じ角度の前と後の写真（`2 Shots`、`Logs/RoomiesFinish/furniture/`）→ 部屋の確認（夜に 6 品を買う→配達所→運んで置く 6/6→「部屋の上」5 個）OK。確認ページに前と後を足した
- 未確認：家具をたくさん置いたときのフレームレート・2 人での確認。自販機・ベッド・貯金箱は目安の 1 万頂点を少し超える。材質の数が多い（自販機 23）ので、重ければ 1 枚の絵にまとめる

## 2026/12/04｜メインの部屋：天井を高く・最初の部屋をシンプルに（家具を買って並べる楽しみを優先）

- 依頼（ゆせさん 22:21「天井が少し低い」「PC は最初からあるけどそれ以外はシンプルなのにして」）
- 天井：床から 2.65m → **3.25m**（`RoomiesRoomSimple.CeilingRaise` = 0.6m の 1 か所）。窓・ドアの高さは変えない。
  `Roomies/Room/1 Raise Ceiling (House Prefab)`：町のプレハブの家の窓の上の壁・正面の壁・屋根の当たり判定・屋根の笠・梁を上げ、ドアの上に壁（Upper door wall）を足す（前の数字から決めるので何度実行しても同じ）。
  外まわりの家（`RoomiesTownRebuild.MainHouse` の UpperTop・RoofBase）・部屋の作り直し（`RoomiesRoomRestyleBuilder.Ceiling`）・部屋の反射プローブの高さも同じ値で上げた。
  吊りランプ・ちょうちんは天井から吊る長さを少し長くし、床からの高さは前とほぼ同じ
- シンプルな部屋（GameRoom だけ。タイトルの部屋は前のまま）：PC の机（RoomComputer の見た目）だけを置く。
  外した物：ソファとこたつ（上のピザ・缶）、テレビのすみ、棚（スロットのおもちゃ・箱）、台所の台（水槽・電子レンジ）とネコのネオン、南の壁の飾り（ダーツ・バスケのゴール・目標の貼り紙・ポスター・電飾）、
  すみの物（段ボールとサメ・扇風機・観葉植物・洗濯物・ボール・靴）、床に散らばった小物 62 個、ラグ、台所の吊りランプとネオン・テレビ・水槽・スロット・電飾の光。
  家に残っていた飾り（植木 2・洗濯かご・スリッパ・玄関マット・かべ掛け時計）も隠した（消さずに非表示）
- 残した物（コードが使う）：ベッド 5 台（SleepManager）・冷蔵庫（NightFridge）・クローゼット（CharacterCloset。消すと実行時に家の外へ作り直される）・ブレーカー（HouseBreaker）・PC（RoomComputer）・出てくる所・配達所の印・FurnitureEditController。
  目標の貼り紙はただの飾りだった（DailyRequestManager とは無関係）ので外した。カーテン・天井の板・吊りランプ・ちょうちんは残した
- 光と色：真ん中の吊りランプ（影）と入口のちょうちんはそのまま。壁を照らす暖かい光を 2 つ、入口の明かり、PC のそばに淡い紫の差し色（ネオンの代わり）、窓の側にうすい青
- 家具ショップと重なる物：玄関マット・かべ掛け時計（家の飾りのコピーを隠した→ショップで買える）、ベッド（本物のベッドは残した）。
  ショップに無い物（一覧だけ）：ソファ・こたつ・テレビ・棚・台所の台・ネコのネオン・ダーツ・バスケのゴール・ポスター・電飾・扇風機・観葉植物・ラグ・段ボールとサメ
- 確認：開いているエディタで作り直し（`Roomies/Room/All`）→ 部屋の確認（`RoomiesPlayCheck` の room：天井まで 3.25m、夜に家具 6 個を買う→配達所に届く→拾って運んで置ける 6/6、
  床に置いた 5 個が「部屋の上」。壁の時計は床ではないので数えない）→ いつもの通しの確認 29 項目 OK。前と後の写真は確認ページ
  （前の部屋では、置き場所に物があって家具がその上に乗り、「部屋の上」が 0 個だった）
- 作り直しの道具がいつもどおり作り直す物（町のまとめたメッシュ・仕上げの絵と材質・反射プローブ）も一緒にコミットした
- 未確認：2 人での確認。床のしみ（デカール）はそのまま（質感の一部として残した）

## 2026/12/04｜貧乏神ずもうの画面の仕上げ（HUD を隠す・白い板・紙袋の横の面）

- ずもうの間は、ふだんの HUD（日・時計、共同口座・家賃、いまの目標）のキャンバスを隠し、ずもう用の表示だけにした（`BinbouSumoUI.hideDuringSumo`。Build Sumo UI が HudThemer の下のキャンバスを入れる）。終わると戻る
- 土俵の手前に浮いて見えた白い板は、真ん中の「仕切り線」の飾り（影の無い白い箱）。一人称で近くから見ると浮いた板に見えるので外した
- 紙袋：紙の絵を箱の 1 面ずつに縮めて貼っていたため、細い横の面が木目のように見えた。横・上・底は無地のクラフト色、前と後ろだけ紙の絵（薄い板）に
- 確認：開いているエディタで配置ツール → 写真 → Play の通し確認。29 項目 OK（ずもうの間は HUD が隠れる・終わると戻る を足した）。確認ページの写真を差し替えた
- 未確認：2 人での確認

## 2026/12/04｜batchmode で配置ツールを実行・エディタの Play で通し確認・見つけた不具合の直し

- Unity が起動していないのを確かめてから（Roomies_save を開いている Unity.exe 0 件）、batchmode で 12/4 の配置ツールを実行（`RoomiesBatchFinish.Build`）。
  1 回目はテストのアセンブリから新しい型が見えずコンパイルエラー → 既存のテストと同じリフレクションに書き直した。2 回目で 9 つすべて OK、前からの物は名前で比べて消えていない
- batchmode の写真で見つけた不具合：**コミックの折り返す文（ナレーション・吹き出し）の幅が 0 で、字が縦に 1 文字ずつ並んだ**（非表示の親の下で TMP の幅を測っていた。表示している親の下で測るようにした）。
  スキップの「▶」がフォントに無く □ になる → 「>>」。配達所の看板がトラックの札に隠れる → 4.5m へ。貧乏神の紫のもやの球が体を隠す → 外した
- ゆせさんの「開いていいよ」（20:14）のあと、ふつうのエディタ（6000.4.7f1）で開き、Play で通す道具 `RoomiesPlayCheck`（メニュー `Roomies/Finish/Play Check (12-04)`）で確認。
  タイトル → あそぶ → 部屋をつくる → 部屋 → コミック 6 ページ（1 コマずつ）→ スキップ → 遊び方 1・2 枚目 → 配達所・クローゼット・ブレーカー → ゲームオーバー → 貧乏神ずもう（説明・試合・落ちて戻る・崩れる・結果）→ ゲームオーバーの画面。**27 項目すべて OK**
  - Steam のロビーは作らず、「部屋をつくる」を押したあとは確かめる道具と同じくホストで直接入った（Steam の画面は未確認）
  - 貧乏神ずもうは 2 人から出る決まりなので、確かめる間だけ sumoMinPlayers をメモリの上で 1 にした（保存していない・戻した）。セーブと遊び方の印は控えを取って戻した
- Play で見つけた不具合：
  - ゲームオーバー（貧乏神ずもう）の間も遊び方のカードと目標が出ていた → 出さない（`TutorialGuide`）
  - P3-2 の吹き出しがコマの下へはみ出す → 細いコマは字を小さく
  - コミックの暗幕の後ろに HUD の目標の紙が透ける → 暗幕を濃く
  - **ブレーカーが前から 180° 逆に置かれていて、レバーのある正面が家の外を向いていた**（前の仮の箱では分からなかった）→ `Roomies/Finish/5 Breaker Faces Room`：正面が部屋（いちばん近い SpawnPoint）の方を向くよう、同じ所を占めたまま回す
- 開いているエディタへの頼みごと：`Logs/RoomiesFinish/cmd.txt` に build・shots・play を書くとエディタが実行する（unity-mcp はエディタ側の許可が無く使えなかったため）。保存していない印のシーンは、中身がディスクと同じときだけ先へ進む
- 材質の差分は URP が古い項目（_MainTex・_Color）を自動でそろえた物
- 未確認：2 人での確認（Multiplayer Play Mode の 2 人目は使っていない）、Steam のロビーを通す流れ、EditMode テスト、音を耳で

## 2026/12/04｜Codex の絵 29 枚の組み込み（依頼の (e)）

- 元：`D:\TK230088\Leica\research\roomies_art_20261204\`（消していない）。1 枚ずつ見た：字の入った絵・別人に見える絵は無し。
  依頼と違う所：P1-3 のアオが笑顔（驚き顔のはず）、P4-3 の背景が倉庫、G1 の大家のめがねがサングラス、G2 は着地でなく歩いている
- 取り込み：`ArtSource/Story/make_story_art.py`（JPG 品質 92・最大 2048px（空だけ 4096px）。PNG のままだと 108MB で LFS でもなかったため。いまは 29MB）。
  縄 T2・空 T4 は左右の端を 160px・96px なじませた（3 枚並べて継ぎ目が見えないのを確かめた）。紙袋 S3 は前の面だけ切り出し。床 S2 はくり返さず床 1 枚に 1 回（黄色い線の継ぎ目を出さない）。説明は `ArtSource/Story/README.md`
- 取り込みの設定は配置ツールが合わせる（`RoomiesArtImport`：くり返す面・空の絵。コミックは Sprite）
- 導入コミックの割り付けを直した：ページを本のような縦長にして、コマの縦横を絵の縦横（2:1・2:3・1:1）にそろえた（前は横に広いページで、絵の上下が半分近く切れていた）。
  ページは形を保ったまま画面に入るいちばん大きな大きさ（高さ 940・幅 1760 まで）。表紙と最後は横長
- 貧乏神ずもう：土 T1・縄 T2（縄に UV を付けた）・岩 T3・空 T4 を使う。土の模様は石ごとに UV を回して、土俵全体でつながるように。説明のカードは G1 を 2.4 秒見せてから G2。
  貧乏神の形を B1 に合わせた（縄の帯・白い毛を何本か）
- 配達所：看板の板に S1、床に S2。紙袋の胴に S3
- 確認：dotnet でコンパイル エラー 0。見取り図（Unity の画面ではない。配置ツールと同じ割り付けを Python で描いた）でコミック 6 ページに絵が切れずに入ることを確かめた。
  未確認：Unity での取り込み・配置・見た目・Play（エディタが起動していない）。T4 の真上・真下のゆがみ

## 2026/12/04｜貧乏神ずもう（ゲームオーバーのあとの押し相撲。依頼の (d)）

- ルール（Leica 経由で決定：押し付け合う・持っていた合計時間が長い人の負け）：ゲームオーバー → 2 人以上なら全員を奈落の上の土俵へ。
  説明と 3・2・1 → 60 秒の試合。左クリックで体当たり（相手が飛ぶ）。貧乏神を持っている人が当てると相手へうつる（うつした相手へは 1.5 秒戻せない）。
  落ちたら 3 秒で土俵へ戻る（貧乏神は付いたまま）。残り 20 秒・8 秒で土俵のふちが外から崩れる。終わったら持っていた秒数がいちばん長い人が「今回の貧乏神」
  （同じなら最後に持っていた人）。結果を 7 秒見せて、全員を部屋へ戻し、前からのゲームオーバーの画面（もう一度／メインメニュー）。
  罰は見た目だけ：負けた人の頭に、次の回の 1 日目だけ小さな貧乏神が乗る。1 人のときは押し相撲をせず、前のとおりゲームオーバーの画面。ホストは Backspace でとばせる
- ルールの数字は 1 か所：`GameBalance` の「貧乏神ずもう」（sumoMinPlayers・sumoIntroSeconds・sumoMatchSeconds・sumoCrumbleAtSecondsLeft・sumoCrumble2AtSecondsLeft・
  sumoRespawnSeconds・sumoShoveCooldown・sumoShoveRange・sumoShoveAngle・sumoShoveSpeed・sumoShoveLift・sumoPassImmunity・sumoResultSeconds・sumoFallDepth）。
  GameBalance.asset にはまだ項目が無く、コードの既定値で動く（Unity で asset を開いて保存すると項目が出る）
- コード：`BinbouSumoRules`（決め方だけ。EditMode テスト 4 件、同じ確かめを dotnet で 11 項目 OK）、`BinbouSumoManager`（GameRoom・NetworkObject。サーバーが進める。
  体当たりは押した瞬間に 1 回だけ RPC、当たりの確かめもその 1 回だけ。落ちたかは参加している数人の高さだけ見る）、`BinbouSumoUI`（GameRoomUI。残り時間・いまの貧乏神・持っていた秒数の表・
  自分が持っているときの紫のふち・体当たりのたまり・説明・結果）。押されたときの勢いは `PlayerMovement.ApplyKnockback`（(b) で足した）
- 配置ツール：`Roomies/Sumo/Build Stage In Open Scene`（GameRoom の町のはるか上 (0, 320, -380) に、真ん中と崩れる 2 つの輪の土俵・俵・吊り屋根と四房・ちょうちん・下の岩・
  浮かぶがれき（ソファ・冷蔵庫・箱・椅子・岩）・奈落の空の球と光る雲、貧乏神の見た目（`RoomiesSumoBuilder.Binbou.cs`））、`Roomies/Sumo/Build Sumo UI`（GameRoomUI）
- DayManager：ゲームオーバーで `BinbouSumoManager.ServerTryStart` を呼び、始まったらゲームオーバーの画面はあとで（`ServerShowGameOver`）
- 「ニメシス」は何か分からないまま（参考にしていない）
- 確認：dotnet でコンパイル エラー 0。未確認：Unity での配置・見た目・Play・2 人での確認・音

## 2026/12/04｜仮の見た目の仕上げ：クローゼット・紙袋・ブレーカー・配達所（依頼の (c)）

- 配置ツール `RoomiesFinishBuilder`（`Roomies/Finish/1〜4`・`All`）。Unity が起動していないので**まだ実行していない**（プレハブ・シーンはまだ前のまま）
  - 1 クローゼット：Visual を作り直す（台輪・本体・笠木・扉 2 枚と鏡板・縦の取っ手・蝶番・背板・上に段ボール 2 つ）。材質は前からの ClosetBody・ClosetDoor・ClosetHandle（テンプレの子）。当たり判定はルートの箱のまま
  - 2 紙袋：Visual/Placeholder（灰色の箱）を消し、Visual/ModelRoot/Bag に口を折ったクラフト紙の袋（折り返し・まち・テープ・マジックの×印）。SmugglingAppearance の placeholder を外す
  - 3 ブレーカー：分電盤の形（小さなブレーカー 6 つ・主レバーの台・注意のシール・配線の管）。前は主レバーが Visual の中にあって**倒れていなかった**（Pivot_Lever/Visual は空）。Pivot_Lever/Visual に赤い主レバーを置いた
  - 4 配達所：DeliveryZone の水色の箱の見た目を隠し（判定はそのまま）、GameRoom に「Roomies_DeliveryYard」（コンクリートの床・縁石・白線と黄色い線・荷物置き場の縞と字・車止め・パレットと段ボール・三角コーン）。
    町のプレハブの看板を日本語に（「配達センター」「荷物はトラックの荷台へ／朝の終わりに発車」）、トラックに隠れていた看板を上へ、浮いていたふちの線と止めたボタンの台を隠す
- トラックは 11/14 に作り直してあり（角の丸い運転席など）、今回は触っていない
- **依頼・調査と食い違い**：12/2 の調査と依頼の「泥棒（HouseBreaker）」は、コードでは泥棒ではなく停電の夜に上げる**ブレーカー**（`HouseBreaker : HomeAppliance`、「ブレーカーを上げる」）。ブレーカーとして仕上げた。夜の出来事の泥棒（空き巣）には、3D の見た目は無い（バナーだけ）
- 確認：dotnet でコンパイル エラー 0。未確認：配置ツールの実行・見た目・Play

## 2026/12/04｜導入コミック（仮の絵で流れ）と遊び方の説明（依頼の (b)）

- **Unity エディタが起動していなかった**（Unity のプロセスなし。最後のコンパイルは 11/26、ログは 11/30）。決まりどおり batchmode は使わず、
  エディタも勝手に起動していない。今回はコードと配置ツールまで。コンパイルは、Unity が作った csproj を写して新しいファイルを足し、dotnet build で確かめた（エラー 0、警告は前からある 16 件だけ）。
  シーンへの配置（配置ツールの実行）・Play での確認・.meta はまだ
- 導入コミック：
  - `IntroComicSync`（GameRoom に 1 つ、NetworkObject）：何コマ目かをホストが配る。進める・とばすのはホストだけ。途中から入った人も今のコマから。
    コミックの間は DayManager の時間を止める（`IntroComicSync.HoldsClock`）。タイトルの「あそぶ」（はじめから）で入ったときだけ出す
    （`IntroComicSync.RequestOnNextGame`。続きから・やり直し・確かめる道具で直接入ったときは出さない）
  - `IntroComicUI`（GameRoomUI）：コマがパッと出る→吹き出し・効果の文字がはじける→ページを左へたたんでめくる。クリック・スペース・Enter・E で次へ（出きっていなければ先に出しきる）。右下にスキップ（ホストだけ）
  - 配置ツール `Roomies/Story/Build Intro Comic`（台本からページ・コマ・吹き出しを組んで GameRoomUI に置く。絵が `Assets/_Art/Comic/<コマID>.png` にあれば貼り、無ければ仮の絵）・
    `Roomies/Story/Place Intro Comic Sync`（GameRoom）。コミック用の小さな絵（紙・網点・枠・吹き出し）と文字の材質は `RoomiesComicArt` が計算で作る
  - 台本に仮の絵の説明（`art:`）を足した。台本を読む `IntroComicScript`（EditMode テスト 2 件。dotnet で同じ読み込みを走らせて 6 ページ・16 コマ・警告 0 を確かめた。Unity のテストは未実行）
- 遊び方の説明：`TutorialGuide`（GameRoomUI。自分の画面だけ）。はじめて遊ぶ人に 7 枚のカードを順に（歩く → 共同口座 → 家賃 → 朝と夜 → 見て E → 稼ぐ → 夜になったら PC と寝ること）。
  言うことをすると次へ・読むだけのカードは数秒で次へ。説明している HUD（時計・口座・家賃の行）を光る枠で囲む。左下の「いまの目標」にもカードの目標を出す（`HudThemer` が `TutorialGuide.Objective` を見る）。
  H でとじる。終えたら PlayerPrefs（Roomies.TutorialDone）に覚える。`Roomies/Tutorial/Reset Done Flag` でもう一度出せる。配置ツール `Roomies/Tutorial/Build Tutorial UI`。文中のキーはキー設定に合わせて置きかえる
- 効果音：`comic/page`・`panel`・`pop`、貧乏神ずもう用の `sumo/*` 7 つ（`ArtSource/Story/Audio/make_story_sfx.py`。耳では聞いていない）
- ほかの人のファイルに足した所：`PlayerMovement`（演出の間は止める `GameInputBlock.Movement`・押されたときの勢い `ApplyKnockback`・`knockbackDecay`）、
  `PlayerInteract`（`GameInputBlock.Interact`）、`DayManager`（コミックの間は時間を止める 1 行）、`MainMenuManager`（はじめからで `RequestOnNextGame`）、`HudThemer`（目標の 2 行）
- 未確認：Unity でのコンパイル・配置ツールの実行・Play・2 人での確認・音

## 2026/12/04｜導入コミックの台本・絵の依頼書・貧乏神ずもうのルール案（依頼の (a)）

- 依頼（ゆせさん 12/4 18:53）：仮の見た目の仕上げ・遊び方の説明・スタート後のアメコミ風の導入・ゲームオーバー後の押し相撲。順に (a)〜(e) で進める。今回は (a) だけ
- 台本 `Assets/_Story/IntroComic.txt`（ゲームが読む予定の文。書き方はファイルの頭）：表紙＋5 ページ・16 コマ。
  3 人がそれぞれ職と家とお金を失う → 1 枚のルームメイト募集のはり紙で出会う → 大家さん「家賃は 3 日ごと、最初は ¥500」→ 共同口座 ¥1,000 →
  稼ぎ方（配達・カジノ・コンビニ・株）とあぶない稼ぎ方・夜の出来事 → 目標の貼り紙 → 窓の外から貧乏神 → DAY 1 の朝
- 絵の依頼書 `Docs/comic_art_brief.md`：コミック 16 枚・ゲームオーバーのつなぎ 2 枚・設定画 2 枚（貧乏神・土俵）・土俵のテクスチャ 4 枚・配達所と紙袋の絵 3 枚。
  絵に字を入れない（吹き出しと看板の字はゲームの側）。Codex 用の英語の依頼文つき。コミックの同期（ホストが進める）と押し相撲のルール案も同じファイルの §7
- ゲームのコード・シーン・プレハブは変えていない
- 未確認：「ニメシス」が何のゲームか（検索で見つからず）。IntroComic.txt の .meta はエディタが取り込んだあとで足す

## 2026/11/26｜部屋の PC：株のニュースを数回で控えめに・家具 12 種の絵

- ゆせさんの返事（11/26 11:14）の 2 つ
- 株のニュース：出た回から `GameBalance.stockNewsShowSteps`（3）回の値動きまで出し、そのあとは帯を残したまま、薄い字の「ニュース：いまはありません」
  （消すと帯の位置が動くので、控えめな表示にした）。全員が同じ tickCount と newsTick を見るので、2 人でも同じに見える（`StockMarket.NewsVisible`・`IsNewsVisible`）
- 町の出来事のニュース（`ServerNudge` の見出し）がその回に決まっているときは、たまたまのニュースを出さない（前は同じ回に上書きされることがあった）
- 家具の絵：Codex の 12 枚（D:\TK230088\Leica\brain\tmp_roomies_furniture_art_20261126）を `ArtSource/Room/pc/make_furniture_art.py` で取り込み
  （README の表と家具の名前で対応。ArtSource/Room/pc/codex_furniture に控え、Assets/_Art/UI/Pc/Furniture/pc_furn_<id>.png）。元のファイルは消していない。
  家具ショップのカードは頭の字のタイルを絵に（家具の id で引く。絵が無い家具はタイルのまま）。家具の効果のアプリの行にも小さな絵
- 確認の道具：PC の確認 30 項目 OK（12 枚の絵が出る・ニュースが 3 回まで出てから「いまはありません」など）。ニュースの確認の間は、ゲームの 6 秒ごとの値動きとたまたまのニュースを止める
  （`StockMarket.DebugHoldAutoTicks`、確認の道具だけが使う。終わったら戻す）。EditMode にニュースの回数のテストを足した。EditMode 274 件・失敗 0。セーブの控えを取って戻した（ハッシュ一致）
- 未確認：2 人での確認

## 2026/11/25｜エモート：ダッシュの Shift と分ける・エモート中は三人称の視点

- 依頼（ゆせさん 21:46「シフトダッシュのエモート別にして。エモート中は tps みたいな周りが見れるような視点にして」）
- キー：最初の割り当てはダッシュ = LeftShift・エモート = G で重なっていなかった。この PC の設定（PlayerPrefs）は「エモート = LeftShift・ダッシュ = G」になっていた
  （キーの設定でエモートに Shift を選ぶと、重なったダッシュが入れ替わりで G に移る）。Shift でエモートの輪が開き、ダッシュのあとで離すとエモートが出ていた
- `GameSettings.MigrateKeyBindings`：キーの割り当ての版（Settings.BindingVersion）を 2 にして、1 回だけ、エモートが Shift ならダッシュを Shift に戻し、エモートを空いているキー（G から順）にする。
  2 回目からは何もしない（あとで自分で選んだ割り当ては変えない）。この PC はダッシュ = LeftShift・エモート = G に戻った
- 三人称の視点（`PlayerMovement`、自分の画面だけ）：エモートを始めると、カメラが 0.35 秒でキャラの正面 3 m・少し上へ。マウスで体ではなくカメラを回す（上下 −20〜60 度）。
  壁や家具にめり込まないよう、太さ 0.22 の球を飛ばして縮める（自分の体と、通り抜けられる判定は数えない）。数値はインスペクター（emoteCamera〇〇）
- 戻る：歩く・跳ぶ（前から）に加えて、E・F・R・しゃがむ・ダッシュのキーでエモートを止めて一人称に戻る。一回きりのエモートは、動き（アニメーターの Emote_〇 の状態）が終わると戻る。
  ダンス（くり返す）は続けている間は三人称のまま。三人称の間は、`PlayerInteract` の案内と操作を止める（カメラが体の外にあり、狙った物と違う物に当たるため）
- 前からの不具合：一回きりのエモートが終わったあとに歩くと、アニメーターの EmoteCancel の合図が残り、次のエモートがすぐ止まっていた。始めるときに `ResetTrigger(EmoteCancel)`（動きそのものは変えていない）
- 確認の道具：`Roomies/Player/Emote Check (Play Mode)`（`RoomiesEmoteCheck.cs`。キーとマウスは InputSystem に入力を送る）→ 8 項目 OK
  （キーが重ならない・Shift+W でダッシュして輪が出ない・正面からの三人称・マウスで見回す・壁で 0.78 m に縮む・歩くとなめらかに戻る・E でも戻る・一回きりは 1.7〜3.2 秒で戻り、ダンスは続く）。
  写真 4 枚は Temp/RoomiesPc/emote/。EditMode にキーの移行のテストを 1 件足した（PlayerPrefs は終わったら元に戻す）
- 確認：EditMode 274 件・失敗 0。Play Mode のたびにセーブの控えを取って戻した（ハッシュ一致）
- 未確認：2 人での確認（相手の画面に三人称のカメラが出ないこと・エモートの動きが見えること）
- 確認の道具の直し：コンビニの確認は、夜に戻したときの夜の出来事で冷蔵庫が壊れると 9 項目落ちていた（今日 2 回）→ お会計の前にもう一度直す。
  PC の確認の「買った直後の値段」は、ゲームの 6 秒ごとの値動きが間に入ると落ちていた → いまの値段と画面が同じかを見る
- 回帰：PC 28 OK・コンビニ 31 OK・バイト 49 OK・カジノ 133 OK・歩行の NG は配達ゾーン 1 か所（前と同じ）

## 2026/11/25｜株アプリ：写真で値段が急に下がって見えた件・ニュースと前回比が食い違って見えた件

- Leica の指摘 2 つを確かめた
- 1（買った直後に ¥263 → ¥217・前回比 0.0%）：ゲームの不具合ではなかった。確認の道具が、買ってから写真を撮るまでに値動きを 4 回（＋ゲームの 6 秒ごとの 1 回）進めていた。
  グラフも 263 のあと一度上がってから下がり、最後の 2 点が 217 で同じ（値段は円の整数なので、小さな動きは 0.0% になる）。
  値動きのたびに「グラフのいちばん新しい点＝画面の値段＝売り買いの値段」「前回比＝最後の 2 点から」を確かめる項目を足した（4 回とも一致）。写真は買った直後と、値動きのあとの 2 枚に分けた
- 2（▼ のニュースなのに +2.7%）：ニュースは出たその回の値動きに効いていた（確認：−20% のニュースで同じ回に 121 → 97）。ニュースの文は次のニュースまで残るので、
  あとの値動きの前回比と並ぶと食い違って見えていた。画面のニュースに「いまの値動き」「N 回前の値動き」を出すようにした（`StockMarket.NewsAge`・`NewsStock`）
- 確認：PC の確認 28 項目 OK、EditMode でゲームのテストの失敗なし（UnitySkills のパッケージのテストが 1 件、ときどき落ちる物）。セーブの控えを取って戻した（ハッシュ一致）

## 2026/11/25｜部屋の PC：P キーのショップを PC にまとめる・ホーム画とモニターの待ち受けを作り込む

- 依頼（ゆせさん 17:42「P キーのショップを消して PC にまとめる」「PC の見た目をもっと作り込む」「いま PC はバイト中になってるけど変えて。PC の画面にして」）
- P キーの家具ショップと、その帯（実行時に作る UI）を消した。`FurnitureEditController` はカタログを持つだけの係にした（GameRoom に置いたまま）。
  注文は PC の「家具ショップ」アプリだけ（前からの `DayManager.BuyFurnitureServerRpc`）。DayManager から前のショップへの結果の呼び出しを外し、`FurniturePurchaseResult` だけにした
- O キーの「家具の効果」の一覧（実行時に作る板）も消し、PC の 3 つ目のアプリ「家具の効果」に移した（みんなの移動の速さ・毎朝の収入・置いた家具 10 個までと、部屋の中か・効いているか）
- HUD の夜の目標の文を「部屋の PC で家具を買って、夜の街を楽しもう」に。FURNITURE_NETWORK_SETUP.md・NIGHT_FURNITURE_TODO.md の操作の説明を直した
- 机のモニターの「バイト中… 稼ぎ ¥18,000」：部屋の作り直しの道具（RoomiesRoomRestyleBuilder.Desk）が置く飾りで、どの仕組みともつながっていなかった。
  道具の表から外し、シーンからも外した（`Roomies/PC/2 Place In Open Scene` が外す。モニターの光も緑から暖色に）。
  代わりに RoomComputer のプレハブの Visual/Screen に待ち受けの絵（Codex の monitor_home。光を受けない材質、色を少し落として白く飛ばない）と、時計（ゲームの残り時間・DAY）
- ホーム画：Codex の壁紙（部屋が既定・町は「壁紙」のボタンで切り替え。選んだ壁紙はその PC の PlayerPrefs に覚える）、アイコン 3 つ（家具ショップ・株トレード・家具の効果。名前の字はゲームの側）、
  右上に時計と日・共同口座と家賃のウィジェット、起動の画面（Codex のしるし＋ROOMIES OS の字＋伸びる棒、0.7 秒）、アプリの窓がぽんと開く動き。窓の見出しにもアイコン
- 絵の取り込み：`ArtSource/Room/pc/make_pc_art.py`（Codex の 7 枚を ArtSource/Room/pc/codex に控えて、Assets/_Art/UI/Pc/pc_*.png に書く。元のファイルは消さない）
- 確認：PC の確認 24 項目 OK（モニターの待ち受けと時計・前の飾りが無い・起動の画面・壁紙の切り替え・3 つのアプリ・注文・家具の効果に並ぶ・株の売り買い・セーブ・朝は注文できない・字の欠け・閉じる）、
  EditMode 273 件で失敗はゲームのテストに無し（UnitySkills のパッケージのテストが 1 件、ときどき落ちる物）。Play Mode のたびにセーブの控えを取って戻した（ハッシュ一致）
- 未確認：2 人での確認、音、家具ショップのカードの絵（いまは色の板と頭の字）

## 2026/11/25｜部屋の PC（デスクトップ・家具ショップのアプリ・株トレードのアプリ）

- 依頼（ゆせさん 11/25 06:21「部屋にあるPCで買い物ができるように。PCの画面が全体で写るようにしてアプリを置く。バフが付く家具を買うアプリ、株トレードのアプリ」）
- 部屋の PC：`RoomComputer`（HomeAppliance。プレハブ `Assets/_Prefabs/Room/RoomComputer.prefab`、机の位置に置く）。見て E →「パソコンを使う」→ 画面全体に PC のデスクトップ
  （`RoomComputerUI`、GameRoomUI に置く。`GameUIRefs.ComputerUI` で受け取る）。アイコンでアプリを開閉、Esc か「とじる」で部屋に戻る。
  開いている間は、その人の移動・視点・操作・Esc メニュー・家具ショップの P キーが止まる（`RoomComputerUI.IsOpen`。手元の画面だけの状態なので、ほかの人には関係ない）。
  日の切り替え・ゲームオーバーのときは閉じる。ほかのお知らせの帯（9000）より上、日の切り替え（10000）より下に出す（9200）
- 家具ショップのアプリ：前からの注文の仕組み（`DayManager.BuyFurnitureServerRpc`。代金・配達・夜だけ・残高の確認はサーバー）をそのまま使う。
  結果を PC の画面にも知らせるため、`DayManager.FurniturePurchaseResult`（その人の画面だけの event）を足した。P キーの家具ショップはそのまま残している
- 株トレードのアプリ：`StockMarket`（GameRoom に 1 つ）。架空の銘柄 6 つ（ルーミー不動産・ねこ鉱業・アフターアワーズ娯楽・こたつ電機・コーナー商店・ハコビ急便）。
  値段はホストが `stockTickSeconds` ごとに動かして全員に配る（NetworkList。日の切り替え中・ゲームオーバー中は止まる）。値動き = e^((ドリフト + 変動 × 正規乱数 + ニュース)/100)。
  ときどきニュースで 1 銘柄が大きく動く。町の出来事と連動させる入口 `StockMarket.ServerNudge(銘柄, %, 見出し)`。
  売り買いは共同口座（理由 `StockBuy`・`StockSell`、手数料 1%）。持ち株は部屋の全員の共同。持ち株・損益（評価額 − 払った額）・値動きのグラフ（`UILineChart`、40 点）
- 調整値は `GameBalance`：stockTickSeconds 6・stockFeePercent 1・stockMaxShares 99・stockNewsChance 0.05・stockNewsPercent 6〜16・stockPriceRange 5〜5000・銘柄の表（略号・名前・最初の値段・変動・ドリフト）
- セーブ：値段・持ち株・払った額（`RoomiesSaveData.stockPrices / stockHoldings / stockCostBasis`。前のセーブでは空 → 最初の値段から。版は上げない）
- 見た目：art_rules.md の色（UI の黒・紫・紙・ソファの黄・キッチンの緑）、角の丸い板（`Assets/_Art/UI/Pc/` の 9 スライスの絵）、文字は HUD と同じ MPLUSU-Black SDF。
  配置ツール `Roomies/PC/1 Build Prefab`・`2 Place In Open Scene`・`3 Build Desktop UI`（`RoomiesPcBuilder.cs`）
- 音：`pc/open`・`pc/close`・`pc/click`（`ArtSource/Room/Audio/make_pc_sfx.py`）。注文・売り買いの成功は store/register・store/coins
- 確認の道具：`Roomies/PC/Check (Play Mode)`（`RoomiesPcCheck.cs`）→ 20 項目 OK（モニターを見ると「E パソコンを使う」・開く・動かない・家具を 1 つ注文（¥300、家具が 1 つ増える）・
  値動き・5 株買う・全部売る・持っていない株は売れない・セーブの書き出しと戻し・朝は家具を注文できない・字が欠けていない・閉じる・もう一度開ける）。
  写真は `Temp/RoomiesPc/shots/`。テキストの枠の高さが足りず、TMP の Ellipsis で行ごと消えていた値段を、Overflow にして直した
- 確認：EditMode 273 件・失敗 0（テスト 2 件追加）、コンビニ 31 OK・バイト 49 OK、1 人での通し確認（下）。Play Mode のたびにセーブの控えを取って戻した（ハッシュ一致）
- 未確認：2 人での確認（2 人が同時に PC を開く・値段が同じに見える・片方の売り買いがもう片方の画面に出る）、音を耳で聞くこと、
  家具の効果の一覧（O キー）を PC へ移すこと

## 2026/11/24｜制作進捗の動画を撮る道具（今週の変更：カジノ・コンビニ・レジ打ちのバイト）

- 依頼（ゆせさん 21:07「修正したところをメインに。今週もルーミーズの制作進捗確認があるから、動画を撮り直して」）
- 動画：`D:\TK230088\Leica\research\roomies\20261124_progress\roomies_progress_20261124.mp4`（2 分 53 秒・1920×1080・30fps・音あり）。場面の時間は同じフォルダの `notes.md`
- 撮る道具（ゲームのコードは変えていない。エディタの道具だけ）：`RoomiesProgressVideo.cs`（録る仕組み）・`RoomiesProgressVideo.Scenes.cs`（場面）。
  メニュー `Roomies/Video/Test Capture (Play Mode)`・`Record Progress (Play Mode)`。Game ビューを 1920×1080 に固定して（終わったら戻す）、毎フレームの絵（HUD も含む）を ffmpeg に渡す。
  時間は 1/30 秒ずつ（Time.captureFramerate）、音は AudioRenderer。録る間だけエディタの音量（AudioListener.volume。この PC では 0 になっていた）を 1 にして、終わったら戻す。
  映像は `Temp/RoomiesVideo/clips/`。撮り直す場面だけを `Temp/RoomiesVideo/scenes.txt` に書ける。新しいパッケージは入れていない（Unity Recorder は使っていない）
- 映画のカメラの場面は、吹き出しや浮かぶ文字がそのカメラを向くよう、撮る間だけそのカメラを MainCamera にする
- 字幕・カード・つなぎ・音の大きさ（-16 LUFS）は Leica のフォルダの `work/build_video.py`（先週の動画と同じ形の字幕。字のないフォントは止める）
- バイトは撮る間だけお客さん 2 人（GameBalance はメモリの上だけ変えて、終わったら戻した。資産は変わっていない）
- 確認：Play Mode のたびにセーブの控えを取って戻した（ハッシュ一致、5 回）、EditMode 271 件・失敗 0
- 未確認：動画を音を出して通しで見ること（波形と音の大きさだけ測った）、2 人での確認

## 2026/11/24｜コンビニ：浮かぶ文字が出た瞬間に 1 コマ左右反対になるのを直す

- Leica の指摘（strip_job_scan の「¥560 お預かり」が左右反対）。写真だけの問題ではなかった：浮かぶ文字（`StoreShop.popText`）は毎フレーム Update で
  見ている人のカメラへ向けるが、演出のコルーチンから文字を出すと Update のあとになり、その 1 コマだけ前の文字の向き・大きさのまま描かれていた
  （ゲームの中でも、見る位置によっては 1 コマ裏返りえた。買い物の「+1 おにぎり」なども同じ道を通る）
- `ShowPop` の最後で `UpdatePop` を呼び、出したその場で向きと大きさをそろえるようにした
- 確認の道具：1 人目のお客さんは、お札を出して「お預かり」が出るところまで撮るようにした（読み取りのコマ送り 23 コマ。すべて正しい向き）
- 確認：バイトの確認 49 項目 OK、EditMode 271 件・失敗 0。Play Mode の前後でセーブの控えを取って戻した（ハッシュ一致）
- 未確認：2 人での確認、音

## 2026/11/24｜コンビニのバイト：帰るときの吹き出しと「お預かり」の文字を直す

- Leica の指摘 2 つ（コマ送りの strip_job_bag・job_change）
- 帰るときの吹き出しが黒い四角だった：文字は入っていた。吹き出し（`NpcSpeechBubble`）は Camera.main（プレイヤーのカメラ）のほうを向く作りで、
  写真用のカメラ（無効にして手で描くカメラ）からは裏が写っていた。遊ぶ人の画面では表が向く（作りは変えていない）。
  確認の道具（`RoomiesStoreJobCheck`）で、撮る間だけ写真用のカメラを有効にして MainCamera にし、終わったら戻すようにした → 白い地・黒い文字で写る
- 帰るときのひとことを増やした：`customerThanksLines` 7 種類、お釣りをまちがえられたあとは `customerLeaveAfterMistakeLines` 3 種類（前は、まちがえたあとは何も言わなかった）
- 「お預かり」「+¥45」などの文字（`JobPopPoint`）：お客さんの横 → お客さんの手前（カウンターの上、店員から見て顔の下）。大きさは `jobPopScale` 0.45、浮き上がる幅も同じ割合で小さく（`StoreShop.ShowPop` に大きさを足した。買い物の文字は前のまま）
- 確認：バイトの確認 49 項目 OK（帰るときのひとことの確認を 4 つ足した。3 回とおした）、EditMode 271 件・失敗 0。Play Mode のたびにセーブの控えを取って戻した（ハッシュ一致）
- 未確認：2 人での確認、音

## 2026/11/24｜コンビニ：レジ打ちのバイト（朝だけ・NPC のお客さん 5 人）

- 依頼（ゆせさん 17:03「コンビニでレジ打ちのバイトもできるようにして」）。設計は報告ページ conbini の「レジ打ちのバイト」の章
- 始め方：カウンターの左の端のタイムカード（「アルバイト募集」の札つき）を見て E → レジの中（`Anchor_Cashier`）へ移る。R でいつでも終える（`Anchor_JobExit` へ戻る）。
  朝だけ（夜・日の切り替え・ゲームオーバーで、その場で終わる）。レジに入れるのは 1 人だけ。お客さん役は NPC だけ
- 1 人のお客さん：とびらから歩いてきて品物を 1〜3 個置く → E で 1 つずつ読み取る（ピッ・金額が回る・袋へ）→ お札を受け取り、ホイールでお釣りの候補 3 つから選んで E
  （引き出し・チャリン）→ E で袋を渡す（お客さんが袋を持って出ていく）。品物の置き方・読み取り・袋・引き出しは、買い物のお会計と同じ物と音を使う
- バイト代（GameBalance、サーバーが決める）：1 人 ¥30、品物を置いてから 10 秒以内に袋を渡すと +¥15、5 人全員ミスなしで終わりに +¥30（最大 ¥255）。
  お釣りをまちがえる・25 秒待たせて帰らせると、その人の分は 0（お金は減らない）。1 人ずつ共同口座へ（理由 `StoreWage`）と本人の稼ぎへ。「今日のおねがい」の稼ぎにも数える
- お客さん用の値段は `StoreShop.kindPrices`（おにぎり ¥140 など）。プレイヤーの買い物（夜・¥300・食材 1 回分）は変えていない
- コード：`StoreShop.Job.cs`（StoreShop を partial にして、同じレジを店員の側から使う）・`GameBalance`（storeJob〇〇）・`SharedMoneyReason.StoreWage`・`DailyRequestManager`
- プレハブ（`Roomies/Store/2 Build Gimmick Prefabs` → `3 Place In Open Scene`）：`Pick_TimeCard`・`Pick_Till`（トリガー）・`Pivot_Customer`（見た目 3 人は Visual/Look_〇、吹き出しは Anchor_Bubble）・
  `Anchor_Cashier`・`Anchor_JobExit`・`Anchor_CustomerDoor`・`Anchor_CustomerCounter`・`Anchor_JobScreen`（店員の側の小さな画面）。形は `RoomiesCasinoArt.Store.cs`（`StoreShopper`・`StoreTimeCard`・`StoreJobScreen`・`StoreJobSign`）。新しい絵は使っていない
- 音 4 つ（`ArtSource/Store/Audio/make_store_sfx.py` の最後に追加。前の音は変わっていない）：`store/timecard`・`job_good`・`job_miss`・`job_end`。音量の表と Audio の README に行を足した
- 確認の道具：`Roomies/Store/Job Check (Play Mode)`（`RoomiesStoreJobCheck.cs`。結果は `Temp/RoomiesStore/job_check.txt`、写真は `Temp/RoomiesCasino/frames/storejob/`）
- 確認：バイトの確認 45 項目 OK（3 回とおして同じ。夜は断る・5 人・お釣りのミス・待たせて帰る・バイト代 ¥135 が共同口座と本人の稼ぎに入る・ミスがあるとボーナスなし・R で終える・夜になると終わる）、
  コンビニの確認 31 項目 OK、1 人での通し確認 133 項目 OK（歩行の NG は配達ゾーン 1 か所で前と同じ）、EditMode 271 件・失敗 0（テストを 1 件追加）。
  重さ：同じ手順の通りから 1,440,986 → 1,442,316 三角形・描画 1,750 → 1,759。Play Mode のたびにセーブの控えを取って戻した（ハッシュ一致）
- 写真で見て直したこと：「+¥45」などの文字がお客さんの顔に重なっていた → 横へ。店員の側の画面が真ん中をふさいでいた → 左の端へ。◀▶ の字がフォントになく □ になっていた → ＜＞ に
- 未確認：2 人での確認、新しい音を耳で聞くこと。作っていない：制服に着替える見た目（着替えの仕組みに関わるため）。あれば良くなる絵：「アルバイト募集」のはり紙 1 枚（Codex）

## 2026/11/24｜コンビニ：レジの裏の棚にラベルを貼る／ポスターを専用のテクスチャにする／EditMode の後始末を直す

- レジの裏の棚（入口の左から見える棚と同じ物）：色の棒だった小物を、届いた 24 枚のラベルの使い回しに替えた
  （上の段：小さいボトル、中：小さいカップめん、下：お菓子のラベルの小箱）。新しい絵は増やしていない。数が多いので軽い形（`lp.Lite`）
- ポスター 2 枚：アトラス（210×280）から外して、専用の 1 枚にした。`ArtSource/Store/make_store_art.py` が `atlas/store_posters.png`
  （1024×1024 に 512×683 を左右 2 枚）を作り、`Roomies/Store/1 Build Building` が `Assets/_Art/Store/store_posters.png` に写す
  （最大 1024・ミップマップ・トライリニア・異方性 8・高品質の圧縮）。マテリアルは `Assets/_Materials/Store/store_posters.mat` の 1 個だけふえた。
  ポスターは「台紙（アトラスの色）」と「絵の面（専用のマテリアル）」の 2 つに分けた（`StorePoster`・`StorePosterFace`・`StorePosterMaterial`）
- `RoomiesRegressionTests` の後始末：`NetworkManager.Shutdown` が残った NetworkObject を `Object.Destroy` で消し、EditMode のエラーのログで
  13 件が落ちることがあった（Play Mode のあとに続けて回したとき）。Shutdown の前に「消さずに」Despawn して、あとで DestroyImmediate するようにした
- 確認：コンビニの確認 31 項目 OK、1 人での通し確認 133 項目 OK（Play Mode のたびにセーブの控えを取って戻した。ハッシュ一致）、
  EditMode 270 件・失敗 0（2 回続けて）。同じ角度の写真で、裏の棚のラベルと、ポスターの文字がくっきりしたことを見た
- 未確認：2 人での確認、音

## 2026/11/24｜コンビニ：Codex の絵 24 枚を、商品・看板・ポスター・のぼりに貼る

- 届いた 24 枚（`D:\\TK230088\\Leica\\brain\\tmp_roomies_store_art_20261124`）を `ArtSource/Store/codex/` に置いた。透明のある 4 枚（店の印・おにぎり・お弁当 2 枚）は、ふちを直した 15:25 の物を使った
- `ArtSource/Store/make_store_art.py`：アトラスに入れる大きさに縮める（高品質の縮小。透明のある絵は、色に透明度を掛けてから縮め、透明な所をその絵の下に来る色で埋める）→ `ArtSource/Store/atlas/`
- カジノのアトラス（`casino_atlas.png`、2048）の空いている所（左下と右下）へ入れた（`RoomiesCasinoArt.cs` の `Images` に `Img.Store〇〇` を 24 個）。マテリアルは増やしていない。カジノの絵の場所は変えていない
- 形を作る道具に、絵を貼る道具を足した：`lp.Wrap`（円柱の帯に 1 周巻く）・`lp.FaceImage`（前向きの多角形）・`lp.FrontImage`・`lp.TopRectImage`。
  手前から見ると +X が左になるので、絵の左右はそれに合わせてある（文字が正しい向きで読めることを写真で確かめた）
- 貼った所：飲み物（ボトル・缶に巻く）・お菓子（袋の表）・カップめん（側面に巻く）・パン（袋の上）・おにぎり（前のシール）・お弁当（ふた）・牛乳（前と後ろ）・
  店の印（看板と横の帯。前の「L 字と星」の形を、絵に差し替え）・レジ袋の印・ポスター（ガラスの内側に外向き 2 枚、売り場の仕切りに 2 枚）・のぼり（店先に 2 本、両面）
- テクスチャの設定：アトラスは、最大 2048・ミップマップ・トライリニア・異方性 16・ミップの切り替えを遅らせる（-0.5）・高品質の圧縮のまま。元の絵は Unity に取り込まない
- 透明のふち：黒い地・白い地に重ねて見て、黒ずみ・にじみは見えなかった
- 説明：`ArtSource/Store/README.md`（どの絵をどこに貼っているか、差し替え方）
- 重さ：売り場の三角形 194,692 → 204,506（ラベルの分）。カジノ前 7.27ms・1,375,222・1,570、通りから 7.85ms・1,432,222・1,739
- 確認：コンビニの確認 31 項目 OK、1 人での通し確認 133 項目 OK、EditMode 270 件・失敗 0。歩行確認は配達ゾーンの NG（前と同じ）と、
  「EXPRESS の荷さばき場」の NG（通り道に配達の箱が転がっていた。前にも出たことがある。箱の位置は乱数で、店からは遠い）。
  Play Mode のたびにセーブの控えを取って戻した（ハッシュ一致）
- 気になる点：ポスターは 210×280 に縮めたので、すぐ近くで見ると少しぼやける（アトラスの空きが足りないため）。くっきりさせるなら、ポスターだけ別のテクスチャにする
- 未確認：2 人での確認、音

## 2026/11/24｜コンビニ（CORNER STORE）：中に入れる店に作り替え、買い物の流れと店の人の会話を追加

ゆせさんの依頼（11/24 12:50）「コンビニを深堀りしたい。見た目から操作する時の演出など気持ちよくして。見た目もローポリをやめて」。

### 調べて分かったこと
- 前のコンビニは、中に入れない 2 階建てのレンガの箱だった（窓は棚の絵、扉は絵、建物ぜんたいが 1 つの当たり判定）。棚・レジ・店員・買う流れ・音・UI は、どれも無かった（ほかのブランチも調べた）。
  「いまある操作を気持ちよくする」ではなく、「買い物そのものを作る」作業になった
- コンビニには値段もお金の決まりも無かったので、**いまある決まりだけ**を使った：買える物は「食材 1 回分」だけで、値段と決まりは冷蔵庫の前で E を押して補充するときと同じ
  （`NightFridge.StockCost` ＝ ¥300、夜だけ・壊れていない・入っていないとき、理由は `UtilityBill`）。冷蔵庫の前で補充する流れは、そのまま残している。新しい値段や効き目は作っていない

### 建物（Roomies/Store/1 Build Building。`RoomiesTownRebuild.Store.cs`）
- 平屋の、中に入れる店にした。外形は前と同じ（x 18.6〜33.6、z -18.7〜-8.7）。前へ出すのは入口のひさし（1.3m）と、店先のごみ箱・足ふきだけ
- 正面は大きなガラスの面と、角の丸い柱。看板の帯（上から見て角が丸く、両脇へ回りこむ）、光る板にオリジナルの印と「CORNER STORE」。帯の下の光の線、夜に正面を照らす光（朝に消える）
- 中：床のタイル、少し光る白い天井、天井の明かり 8 つと光 4 つ、天井ぎわのさんご色の線、横の窓 2 つ
- 町の作り直しの表（外壁・屋上・看板の灯具と光）から、前の店の分を外した（`StoreBuiltSeparately`）。表から消すため、Town/1・2・3 を実行し直した
  （カジノのまとめた形の数は、前と同じ 49・84,504 三角形のまま）。シーンの Demo/pCube1（前の店の形のクリーム色の箱）は表示を切った（当たり判定は持っていなかった）
- 素材を 4 つ足した（`town_store_wall`・`town_store_floor`・`town_store_ceiling`・`town_store_coral`）。小物はカジノと同じアトラスとマテリアルを使う（色見本を足した）

### 売り場と買い物（Roomies/Store/2 Build Gimmick Prefabs → 3 Place In Open Scene）
- `Assets/_Prefabs/Store/StoreShop.prefab`（`StoreShop`）：扉つきの冷蔵ケース（飲み物・牛乳）、扉のない冷蔵ケース（おにぎり・お弁当）、パンの棚、両側に並ぶ棚 2 つ（お菓子・カップめん。端にも小さな棚）、
  アイスのケース、レジのカウンター（レジ・読み取りの台・温かい物のケース）、うしろの棚、コーヒーの台、雑誌の棚、カゴ。商品は 1 つずつ形で並べてある（棚の物は軽い形）
- 流れ：棚を見て E でカゴへ（R で 1 つ戻す。3 つまで）→ レジを見て E でお会計 → E で支払う（共同口座から ¥300）→ E で袋を受け取る（家の冷蔵庫に食材が入る）
- 演出：商品が棚から弧を描いて飛び、「+1 おにぎり 2/3」の文字が浮く。お会計では商品がカウンターに並び、1 つずつ読み取りの台を通って赤い光とピッという音、画面の金額が回る（¥100 ずつ。合計は冷蔵庫と同じ ¥300）。
  支払うと引き出しが開いてベルとおつりの音、レシートが出て、袋が滑ってくる。受け取ると袋が飛んで消える
- お金・カゴ・お会計の段階はサーバーだけが決め、動きは全員の画面に同じように出す（カゴは `FixedString128Bytes`、段階・買う人・金額は NetworkVariable、動きは RPC）。
  あとから入った人には、いまの段階に見た目をそろえる。支払いを 25 秒待っても払わなければ取り消し（お金は動かない）、袋は 15 秒で自動で渡す
- 冷蔵庫に足した口：`NightFridge.CurrentStockBlock`（入れられない理由）・`StockCost`・`ServerStockBought()`（払い終えた食材を入れる）。冷蔵庫の前で補充する流れは変えていない
- `StoreDoor.prefab`（`StoreAutoDoor`）：人が近づくと 2 枚のとびらが左右に開き、チャイム。開くかどうかはサーバーが 0.12 秒おきに人の位置だけを見て決め、全員に配る。
  とびらに当たり判定はない（通れなくならないように）。外から入ってきた人がいると、店の人が「いらっしゃいませ」
- `StoreClerk.prefab`：カジノの店の人と同じ仕組み（`CasinoClerk`、鍵は売らずに話すだけ）。制服とひさしはさんご色。世間話 9 種類。
  お会計の「お預かりします」「¥300 になります」「ありがとうございました」は、レジ（`StoreShop`）が同じ吹き出しで言う
- 店の中の物は太陽の影を落とさない（屋根と壁で光が届かない。影を描く回数が 400 ほど増えていた）

### 音（`ArtSource/Store/Audio/make_store_sfx.py` → `Assets/Resources/Audio/store/`）
- 12 個：入店のチャイム（オリジナルの 2 音）・自動ドア・手に取る・戻す・カゴがいっぱい・カウンターに置く・読み取り・金額・引き出し・おつり・レシート・袋。どれも計算で作った音。音量の表に 12 行足した

### 確認
- コンビニの確認（Play Mode。`Roomies/Store/Check (Play Mode)`）：31 項目 OK（自動ドア・いらっしゃいませ・歩いて入れる・カゴ・4 つ目を断る・戻す・昼は断る・お会計・支払い（¥300 ちょうど）・冷蔵庫に入る・袋・冷蔵庫がいっぱいなら断る・カゴを空にする・世間話）
- 1 人での通し確認 133 項目 OK、歩行確認は配達ゾーンの NG 1 件だけ（前と同じ）。「CORNER STORE の扉」の道は「入れない」から「歩いて入れる」に変えた（通った）
- EditMode：270 件・失敗 0（`StorePrefabsAreWired`・`EveryStoreSoundUsedInCodeHasAFileAndALevel` を足した）
- 重さ（いちばん新しい回）：通りから 8.00ms・三角形 1,421,130・描画回数 1,736、カジノ前 8.53ms・1,376,658・1,608
  （前の回：通りから 6.6〜7.0ms・約 1,046,000・約 1,730、カジノ前 6.6〜7.4ms・約 1,127,000・約 1,590）。描画回数は同じくらい。
  三角形は +37〜25 万（棚に並ぶ商品と、ガラスごしに見える売り場）。描画の時間は +1ms 前後に見えるが、店が見えない出発地点の画面も回ごとに 9.8〜14.4ms と大きく揺れていて、
  店の分（三角形・中の光 4 つ）と、PC の側の揺れとを、まだ切り分けられていない。棚の商品は軽い形にして 284 万 → 142 万まで減らした。
  店の中の物の影を切ったら、描画回数が 2,130 → 1,736 に戻った（影を描く回数が増えていた）
- Play Mode のたびにセーブの控えを取って戻した（ハッシュ一致）。2 つ目のエディタは起こしていない。Bob は触っていない

### 残り・未確認
- **2 人での確認は未実施**（カゴ・お会計・とびら・吹き出しが 2 人の画面で同じに見えるか）
- **音は耳で聞いていない**
- 袋は家まで持って帰らない（受け取ると、冷蔵庫に入ったことになる）。持って帰る形にするかは、ゆせさんに決めてもらう
- 商品のラベル・看板の印・ポスターは、いまは色だけ。Codex に 24 枚の絵を頼む一覧を作った（`D:\\TK230088\\Leica\\brain\\tmp_roomies_store_art_20261124\\REQUEST.md`）
- 奥の壁（外）は、まだ無地に近い（線とお店の人の出入り口だけ）
- 報告ページ：`D:\\TK230088\\Leica\\brain\\tmp_roomies_casino_build_20261123\\conbini\\index.html`

## 2026/11/24｜カジノ：音の終わり方・つなぎ目・大きさの直し（Leica の波形の点検）

別のセッションで波形を数字で点検した結果（Leica 経由）を受けて、`ArtSource/Casino/Audio/make_casino_sfx.py` を直して作り直した。
測り方は、最後の 10ms と、その手前 10ms の RMS（dBFS）。点検の道具はスクラッチパッドの `sfxmeasure.py`（リポジトリには入れていない）。

| 音 | 問題 | 直し | 前 → 後 |
|---|---|---|---|
| `slot_jackpot` | 最後まで鳴ったまま、最後の 1ms で切れる | 余韻を 0.4 → 0.6 秒にのばし、最後の 0.1 秒をなめらかに小さく（`save` の `fade`） | 最後の手前 10ms −22.0 → −48.7 dB、最後の 10ms −23.1 → −62.5 dB（長さ 3.2 → 3.4 秒） |
| `slot_win_big` | 同じ | 余韻 0.3 → 0.5 秒、最後の 0.09 秒を小さく | −22.9 → −47.8 dB、−23.6 → −64.0 dB（長さ 1.94 → 2.14 秒） |
| `slot_reach_miss` | 最後が急に切れる | 最後の 0.045 秒を小さく | −27.5 → −38.2 dB、−30.2 → −58.7 dB |
| `slot_reel` | 長さ 1.0 秒なのに、0.9 秒ごとに頭から鳴らし直していた | 長さを 0.9 秒にして、最後の 0.06 秒を頭へ重ね、つなぎ目が自然につながる形に（カチカチは 0.045 秒おきで、0.9 秒にちょうど 20 回）。頭と終わりの 3ms のつなぎもしない（`loop`） | つなぎ目の値の差 0.017（山の高さ 0.45）。0.9 秒の所 −25.6 dB と、頭 −21.8 dB（頭にカチッが 1 つ入る） |
| `roulette_stop` | 直前の回転音より 11 dB 小さい | 出だしのはねる音の鋭い山を、やわらかく抑えて（`tanh`、強さ 2.6）、全体を大きく | RMS −27.9 → −21.3 dB（+6.6 dB）、短い区間の最大 −24.4 → −17.8 dB |
| `elevator_ding`・`slot_lose`（急がない物） | 最後が少し急に切れる | 最後の 0.15 秒・0.05 秒を小さく | −40.1 → −72.1 dB、−35.0 → −47.8 dB |

- 乱数の使い方は前と同じに保った（`slot_reel` は、前と同じだけ乱数を使ってから、別の乱数で音を作る）。ほかの音のファイルは変わっていない（差分なし）
- `Assets/Resources/Audio/README.md` のカジノの表に、`slot_*` の 15 個と `chips_slide` を足した
- 確認：EditMode 268 件・失敗 0（`EveryCasinoSoundUsedInCodeHasAFileAndALevel` を含む）
- **未確認：耳では聞いていない**（数字で測っただけ）。`roulette_stop` は、抑えたぶん出だしのはねる音が少しやわらかくなっている

## 2026/11/24｜カジノ：ほかの音を仮に使っていた所を、専用の音に

ゆせさんの依頼（11/24 06:33）の 4。

- 先に、いまの状態を調べた。依頼にあった「エレベーター・ルーレット」は、11/23 夜の仕上げで、もう専用の音（計算で作った音）になっていた
  （`casino/elevator_open`・`_close`・`_move`・`_ding`、`casino/roulette_spin`・`_stop`）。PROGRESS.md の古い記録（「仮に使っている」）が残っていただけ
- カジノと NPC のコードで、ほかの音を仮に使っていた所は、残り 3 つだった。専用の音を足して差し替えた（どれも計算で作った音。録音や外部の素材は使っていない）

  | 所 | 前（仮） | いま |
  |---|---|---|
  | エレベーターの階のボタン・鍵穴（`CasinoElevatorButton`） | `ui/confirm`（メニューの決定音） | `casino/elevator_button`（押し込むカチッ＋短い電子音） |
  | 店の人から鍵を買えたとき（`CasinoClerk`） | `ui/confirm` | `casino/key_sold`（カウンターに置く音 → 鍵束の音 → 明るい 2 音） |
  | 店の人・警察の吹き出しが出るとき（`NpcSpeechBubble`） | `ui/emote`（エモートの音） | `casino/talk`（やわらかい声のような短い音が 3 つ） |

- 作り方：`ArtSource/Casino/Audio/make_casino_sfx.py` に足した。新しい音は、いつも最後に作る（途中に足すと乱数の順が変わって、前からある音が変わってしまう。
  今回、いちど途中に足して 14 個の音が変わったので、最後へ移して元に戻した。前からある音のファイルに差分はない）
- 音量の表（`SfxLevelsBuilder.cs`）に 3 行足し、`Roomies/Audio/Rebuild Sfx Levels` を実行した。`Assets/Resources/Audio/README.md` の表も足した
- テストを 1 件足した（`EveryCasinoSoundUsedInCodeHasAFileAndALevel`）：コードに書いてある `casino/〇〇` の音は、どれもファイルと音量の表の行がある。上の 3 つのコードが `ui/` の音を使っていない
- 確認：EditMode 268 件・失敗 0。1 人での通し確認 132 項目 OK（項目の数は、カードの出方で回ごとに変わる）、NPC と外観の確認 24 項目 OK、歩行確認は配達ゾーンの NG 1 件だけ（前と同じ）。
  Play Mode のたびにセーブの控えを取って戻した（ハッシュ一致）
- **未確認：音は、耳で聞いていない**（波形を計算して書き出しただけ）。長さは、ボタン 0.20 秒・鍵 0.90 秒・話しはじめ 0.42 秒。聞いてみて合わなければ、スクリプトの数字を直す
- 残り：カジノの音は、すべて計算で作った音のまま。録音した音や、買った素材に替える話ではない（替えるなら、同じ名前でファイルを置けば鳴る）。
  ブラックジャックの勝ち負けの音（`blackjack/win` など）は、前からある専用の音なので、そのまま

## 2026/11/24｜テスト：前から失敗していた EditMode の 13 件を直す

ゆせさんの依頼（11/24 06:33）の 3。直したのは `Assets/Tests/Editor/RoomiesRegressionTests.cs` だけ。ゲームのコードは変えていない。

- 13 件とも、ゲームの不具合ではなく、テストの組み立てが EditMode に合っていなかった（10/25 の「失敗 14 件を修正」は、Unity につながらず実行されないままだった）
- 原因と直し
  - **11 件：`NetworkObject.Spawn()` で例外**。EditMode では `NetworkManager` の Awake / OnEnable が動かず、`NetworkManager.Singleton` が空のままだった。
    SetUp で `SetSingleton()` を呼び、TearDown で外す形にした
  - その先で出てきた物
    - ゲームの管理役（`SharedMoneyManager`・`DayManager` など）は Awake で `Instance` に自分を入れる。EditMode では動かないので、テストで作った物には Awake を呼ぶ（`Wake`）。
      `Instance` は TearDown で空に戻す
    - 鉱石：`NetworkTransform` は補間の入れ物を Awake で作る。テストで作る鉱石は補間を切る
    - 売る・没収する：NGO が `Object.Destroy` を呼び、EditMode では Unity がエラーのログを出す。そのログを 1 回見込む（`ExpectEditModeDestroyLog`）
    - 家具・配達の箱：ゲームが自分で Instantiate するので、テストから Awake を呼べない。プレハブを写して補間だけ切った「見本」を渡す（`EditModeTemplate`）。数えるときは、出現した物だけを数える
  - **2 件：`DeliveryZone` の `maxBoxCount` が無い**。箱の数は `GameBalance`（`deliveryLooseBoxes`・`deliveryMaxBoxes`）で決まる形に変わっていた。
    テストを、いまのコードの決まり（町に出しておく数。全体の上限は超えない）に合わせた
- 結果：EditMode 267 件 → 合格 266・失敗 0・スキップ 1（スキップは前から）。2 回続けて同じ結果。テストのあとで、シーンに物は残っていない（ルートの数は同じ・未保存の変更なし）
- テストのあとに Play Mode で通し確認：133 項目 OK、歩行確認は配達ゾーンの NG 1 件だけ（前と同じ）。セーブは控えを取って戻した（ハッシュ一致）
- 前の回に 2 回出た歩行確認の「EXPRESS loading dock」の NG は、今回は出なかった（配達の箱の位置は乱数。カジノの変更とは無関係と見てよさそうだが、出る回がある）
- 残り：これらのテストは EditMode で NGO を動かしているので、「Awake を呼ぶ」「補間を切る」などの手当てに頼っている。NGO を更新したら、また直しが要るかもしれない

## 2026/11/24｜カジノ：トランプの角と画質／角ばった所の直し／Codex の絵 15 枚の差し替え

ゆせさんの依頼（11/24 06:33）の 1 と 2。確率・配当・勝ち負けの決まりは変えていない。

### 1. トランプ（ブラックジャック・ハイ＆ロー共通）
- **角**：札の板（表・裏）の四隅を、形で丸く切った（`RoomiesCasinoArt.Cards.cs` の `CardFace`・`CardBack`。半径は横幅の 7% ＝ `CardCorner`）。厚みのふちも付けた。
  絵のほうは、マスいっぱいに紙の色を敷く（角を絵で切らない。絵を作るスクリプトの `CARD_RADIUS` と同じ値にする）
- **画質**：絵 `casino_cards.png` を 2048×1024（1 枚 146×256）→ 4096×2048（1 枚 372×409、11 列 × 5 段）にした。角の数字とスートを大きく・太く。
  取り込みは、最大 4096・トライリニア・異方性 16・ミップの切り替えを遅らせる（-0.5）・高品質の圧縮（PC は BC7）
- **並びが変わった**：番号 = スート × 13 + 数字 − 1、番号 52 が裏面、番号 53 がチップの模様 4 色。動かす側は `BlackjackTableView.CellST`（`HiLoTableView` も使う）。
  インスペクターの値は `atlasColumns`・`cellU`・`cellV`（`atlasRows` は無くした）
- **ハイ＆ロー（Leica の指摘）**：めくり途中の立った札が、奥の「手持ちの額」の札に重なっていた。札を並べる所を手前へ（z 0.12 → 0.185）、額の札を奥へ（-0.12 → -0.19）、
  めくる高さを低く（7cm → 1.5cm。`flipLift`）、札を 1.35 倍 → 1.25 倍にした。山は、札と同じ大きさ・角丸の束にして、上に裏面の札（`Visual/DeckTop`）

### 2. ほかに直した所
- ルーレット：受け皿 16 角 → 40 角、盤 24 角 → 48 角
- チンチロ：台 24 角 → 36 角、どんぶり 20 角 → 28 角。サイコロの目を四角 → 丸にして、面の平らな所の中へ寄せた
- 飾りのチップ（ブラックジャック・ハイ＆ロー・チンチロ・バーなどの上）：1 本の円柱 → 1 枚ずつ、色の胴と白いふちに分けて積む（`lp.ChipStack`）
- 動くチップ（賭け金・払い戻し）：上の面に模様（`Art.ChipTop`。トランプと同じマテリアル）
- アトラス `casino_atlas.png`（台の上の絵）：異方性 4 → 16、トライリニア、ミップの切り替えを遅らせる。元の絵（1024×1024）はそのまま

### 3. Codex の絵 15 枚
- `D:\\TK230088\\Leica\\brain\\tmp_roomies_casino_art2_20261124` の 15 枚（更新時刻 06:45〜06:48）を `ArtSource/Casino/Screen/codex/` に入れ、`make_casino_screen_art.py` で作り直した
  （シンボル 5・背景 2・光・コイン・きらめき・トランプの裏面・絵札 3・チップの模様）
- スロットの絵の大きさを倍にした（シンボル 256 → 512、背景 384×560 → 768×1120、光 512 → 1024、コイン・きらめき 128 → 256）。
  取り込みは、最大サイズ 1024 → 2048（前は背景が縮められる設定だった）、トライリニア、異方性 4、高品質の圧縮
- 透明のふち：縮めるときに、色へ透明度を掛けてから縮める形にした（`fit`）。白い地・黒い地に重ねて見て、黒ずみ・にじみは見えなかった
- トランプの裏面：届いた絵は角の外が透明で、そのまま広げると角が黒く出た。絵のある所だけ切り出し、紙の色の札の上に白いふちを残してのせる形にした
- 絵の感じ：シンボルと背景は、つやのある描き込んだ絵（依頼の「フラットな絵」より、にぎやか）。合わなければ `codex/` の絵を外して作り直すと、前の絵に戻る

### 確認
- 1 人での通し確認 133 項目 OK、EditMode 267 件・新しい失敗なし。Play Mode のたびにセーブの控えを取って戻した（ハッシュ一致）
- 歩行確認：配達ゾーンの NG（前と同じ）のほかに、「EXPRESS loading dock」の NG が、最後の 2 回で出た。通り道に配達の箱（`Nomal_Box(Clone)`）があって止まっている（止まった場所は 2 回で違う）。
  箱の置かれる位置は乱数（`DeliveryZone` の `spawnJitter`）で、カジノからは離れた場所。今回の変更と無関係と言い切れるほどは確かめていない
- 重さ（カジノ前）：6.68ms・1,127,168・描画回数 1,588。建物の三角形は 76,536 → 84,504（飾りのチップを 1 枚ずつにした分）。
  途中の 1 回だけ描画回数が 1,627 と出たが、次の 2 回は 1,586・1,588 だった
- 未確認：2 人での確認、音
- 報告ページ：`D:\\TK230088\\Leica\\brain\\tmp_roomies_casino_build_20261123\\cards\\index.html`

## 2026/11/24｜カジノ：ハイ＆ローを、台の上の実物のトランプに

Leica 経由の依頼（ブラックジャックの「台の上の実物」の延長）。確率・配当・勝ち負けの決まりは変えていない。

- **カード**：文字（「8♠」）で出していたカードを、台の上の実物にした。`HiLoTableView`（`Assets/_Scripts/Casino/`。見た目と音だけ）が、プレハブに置いてある 6 枚（`Pivot_Card_1〜6`。ふだんは隠す）を出し入れして動かす。
  トランプの絵・マテリアル・チップの形は、ブラックジャックと同じ物（`RoomiesCasinoArt.Cards.cs`）。台が広いので 1.35 倍で置く
  - はじめる：賭け金のチップが置かれ、1 枚目が山（`Anchor_Deck`）から滑ってきて表になる
  - 上か下か：次のカードが裏のまま滑ってきて（0.32 秒）、ひと呼吸おいて（0.18 秒）、めくれる（0.3 秒）。当てるたびに右へ並ぶ
  - 外れ：賭け金のチップが親のチップ入れ（`Anchor_Tray`）へ下がる／受け取る：払い戻しのチップがチップ入れから滑ってくる／終わり：0.8 秒見せてから片付ける
- **全員に同じ並び**：`HiLoTable` に、カードの並び `cardsNet`（FixedString32Bytes。符号は `BlackjackTableView.Encode`）と賭け金の段 `betIndexNet` を足した。
  動きは RPC（`StartedRpc`・`RevealRpc`・`CollectedRpc`）で全員へ送り、あとから入った人・階の出し入れで表示が戻った人は `cardsNet` で台の上をそろえ直す（`SnapView`）
- **めくる前に結果が読めないように**：手持ちの額と倍率の文字は、台の上でカードがめくれた瞬間に変える（`holdTexts`。前は、押した瞬間に変わっていた）。
  サーバーは、値を変える前に `RevealRpc` を送る。当たり外れの音も、めくれた瞬間に鳴らす
- **立て札**：「？」のカードを出していた板は、上と下の倍率を出す札にした（`Anchor_Card` → `Anchor_Odds`、`cardText` → `oddsText`）。台の形（`RoomiesCasinoArt.Games.cs`）は、立て札を黒い板に、チップの飾りを親のチップ入れとして右の奥へ寄せた
- 配置ツール：`Roomies/Casino/2 Build Gimmick Prefabs`（`RoomiesCasinoBuilder.HiLoCards.cs`。続けて `3 Place In Open Scene`）
- 確認の道具：通し確認にハイ＆ローの項目を 7 つ足した。コマ送りの写真は `Roomies/Casino/Demo/Capture HiLo Frames (Play Mode)`（6 回遊ぶ。`Temp/RoomiesCasino/frames/hilo/`）
- 確認：1 人での通し確認 133 項目 OK、歩行確認は配達ゾーンの NG 1 件だけ（前と同じ）、EditMode 267 件・新しい失敗なし（プレハブの割り当てのテストを 1 件足した）。
  重さ（カジノ前）：7.03ms・1,118,926・描画回数 1,585。Play Mode のたびにセーブの控えを取って戻した（ハッシュ一致）
- 未確認：2 人での確認（並びとチップが 2 人の画面で同じか）は、まだ実行していない。音は耳で聞いていない
- 報告ページ：`D:\\TK230088\\Leica\\brain\\tmp_roomies_casino_build_20261123\\hilo\\index.html`
- 次（ゆせさん 11/24 06:33）：トランプの角を丸く・画質を上げる（ブラックジャックと一緒に）、Codex の絵 15 枚の差し替え、前から失敗している EditMode 13 件、仮の音

## 2026/11/24｜カジノ：近くの写真で外観の飾りが消えていた件の調べ／三角形の増えの原因

- **指摘**：前の回の `after_c1_front.jpg`（正面の近く）で、塔・アーチ・ひさし・電球の列・付け柱・冠が写っていなかった。まとめた部品の「描く範囲（bounds）」がおかしく、近いと消えるのでは、という疑い
- **調べた結果：ゲームでは消えない。ただし、あの 1 枚がそう写った理由は、再現できず、突き止めていない**
  - まとめた部品の bounds：建物の 49 個すべてで、メッシュの範囲と、頂点から計算し直した範囲が一致（`Roomies/Casino/Stats` に確認を足した。まとめた部品ごとの範囲・三角形・影の有無も書く）
  - LODGroup は建物の中に 0 個。カリング距離の設定もない
  - 同じカメラで、作り直した直後・スクリプトを読み込み直した直後を含めて 6 回撮り、6 回とも飾りが写った
  - Play Mode で、正面の近く・入口の真下・左右の歩道・入口の横の 5 か所から、視界に入る飾りの部品がすべて描かれていることを確かめた
    （`Roomies/Casino/Demo/NPC Talk Check (Play Mode)` に項目を足した。写真は `Temp/RoomiesCasino/frames/npc/facade_near_*.png`）
  - 消えていた 1 枚は、壁と窓は写っていて、アトラスを使う部品と、隣の店の窓の明かり（今回まとめ直していない）だけが無かった。
    作り直しで絵とメッシュのファイルを書き換えた直後の最初の 1 枚だけに起きた、撮る道具の側の出来事と見ているが、推測
- **三角形が 5 万増えた件**：別の原因。2 素材の部品を「まとめない／まとめる」で作り直して、カジノ前の同じ場所で測り比べた
  - まとめない：7.37ms・1,063,846・描画回数 1,657　／　まとめる：7.27ms・1,118,926・描画回数 1,586
  - まとめると、建物じゅうの電球や照明が 1 つの大きな形になり（光る部品 19,072・小物 13,492 の三角形）、一部しか見えなくても全部を描く。三角形は増え、描画回数は 71 減る。
    描画の時間は揺れ（0.5ms ほど）の中で同じ。前の回の「6.85ms」は揺れの範囲だった。いまは、まとめる形のまま
- **確認の道具の直し**：NPC の確認の「警察が立ち止まる」が、ときどき NG になっていた（4 回のうち 2 回）。決まった秒数だけ待って測っていたので、立ち止まる前に歩いた分が混ざっていた。
  立ち止まる（Greet になる）まで待ってから測る形に直した。2 回続けて OK（動き 0.00m）。警察のコード（`SmugglingPolicePatrol`）は変えていない
- 確認：1 人での通し確認 125 項目 OK、NPC と外観の確認 24 項目 OK、歩行確認は配達ゾーンの NG 1 件だけ（前と同じ）、EditMode 266 件・新しい失敗なし。
  Play Mode のたびにセーブの控えを取って戻した（ハッシュ一致）。2 人での確認は、まだ実行していない

## 2026/11/24｜カジノ：小さな仕上げ（吹き出しの位置・屋上の冠・部品のまとめ）

- **店の人の吹き出しが帽子に重なる**：`Anchor_Bubble` を 0.85 倍にして、体の中心から 1.25m 離した（x -1.25・y 1.5・z 0.2）。1 階・2 階・3 階の店の人は同じ作り（`RoomiesCasinoBuilder.Gimmicks.cs`）なので、3 人ともそろった。
  話しかけている人の目の位置から撮って、3 人とも帽子に重ならず全文が読めることを確かめた
- **屋上の冠が奥まって小さい**：段を高く・広くした（下の段 12.4×0.9m → 13.6×1.5m、上の段 8.8×1.1m → 10.2×1.8m、看板の板 6.8×2.0m → 8.6×2.9m、CASINO の文字 1.25 → 1.9m、王冠のネオン 2.0 → 2.8m）。
  正面の壁より 0.5m 前へ張り出した（前のひさしの 1.5m より内側。左右は建物の幅の中）。看板を照らす夜だけの光（`Shop light - CASINO crown`）を 1 つ足した
- **描画回数**：照明・電球の列・塔の飾り・アーチなど「ふつうの面＋光る面」の 2 つの素材を持つ部品が、まとめる対象から外れていて、1 つずつ別に描かれていた。
  `CombineGroups`（カジノの 3 グループだけが使う）の間は、素材が 2 つ以上の形も、素材ごとに分けてまとめる形にした（`RoomiesTownRebuild.Combine.cs` の `combineMultiMaterial`）。
  町のほかのグループをまとめる道（`9 Combine For Speed`）は前のまま。光る素材（名前に glow）は影を落とさない
- 数：建物の部品（レンダラー）91 → 49、三角形 75,780 → 76,536、マテリアル 10 のまま
- 重さ（カジノ前）：描画 6.85ms、三角形 1,118,926、描画回数 1,583（前の回は 7.43ms・1,064,266・1,699。描画の時間は回ごとに 0.5ms ほど揺れる）。
  画面全体の三角形が 5 万ほど増えた理由は突き止めていない（建物そのものは 756 の増え。まとめた部品が影を落とすようになった分と見ているが、未確認）
- 確認：1 人での通し確認 122 項目 OK（項目の数はカードの出方で回ごとに変わる）、歩行確認は配達ゾーンの NG 1 件だけ（前と同じ）、EditMode 266 件・新しい失敗なし。
  NPC の確認は 18 項目 OK。ただし 3 回のうち 1 回、「警察が立ち止まる」が NG（止まるまでに 0.08m 動いた。合格の線は 0.05m。OK の回は 0.03m）。警察のコードは今回触っていない。確認の線がきわどい
  （3 回のうち 1 回は、写真のフォルダを自分のシェルが開いていて消せず、確認が動かなかった。ゲームの問題ではない）
- Play Mode のたびにセーブの控えを取って戻した（ハッシュ一致）。2 人での確認は、まだ実行していない

## 2026/11/24｜カジノ：Leica の写真の確認で見つかった所の直し（塔・吹き出し・SLOTS のネオン ほか）

- **角の塔が中の部屋へ突き出ていた**：塔を丸ごとの円柱で作っていたので、2 階・3 階の部屋の角にレンガの円柱が入り込んでいた。
  屋根より下は「正面の壁の面より前に出ている弧」だけを作る形にした（`RoomiesCasinoArt.Facade.cs` の `TurretBody`・`TurretTrim`・`LatheArc`）。屋根より上（白い帯・電球・丸屋根）は丸ごとのまま。外からの見た目は同じ
- **付け柱が窓の前を通っていた**：屋上まで通した 4 本が、2 階・3 階の窓の前にあり、中から窓ごしに白い柱が見えていた。
  階ごとに、窓と窓の間へ置き直した（入口の両わき：ひさしの下まで／1〜2 階：x 3.8・11.8／3 階：x 5.2・10.4）。壁の面より奥へは入れていない
- **1 階のラウンジの右のレンガ**：これは塔ではなく、通用口の開口の内側（壁の厚みの面）で、作業前からあった。中からレンガの柱のように見えるので、木の板（厚さ 1.2cm）を張った。扉の開け閉めと通り抜けは確認した
- **店の人の吹き出しが看板に隠れる**：吹き出しを、看板（CASHIER・HOST）より下・体の横へ移した（`Anchor_Bubble` を x -1.0・y 1.45・z 0.2）。看板より下に収めたので、近くからも遠くからも隠れない。
  話しかけている人の目の位置から撮って、全文が読めることを確かめた
- **「SLOTS」のネオン**：ネオンの文字と線が、壁の柱（壁から 12cm 出ている）より奥にあり、真ん中の柱で O が隠れていた。柱より手前（壁から 16〜20cm）に出した
- **¥300 の看板が裏返し**：これは看板ではなく、通りに置いてある配達の箱の値札。値札は遊んでいるときだけ、見ている人のほうを向く（`DeliveryItem.LateUpdate`）。
  再生せずに撮った写真では向きが変わらないので、裏から見ると左右反対に写る。Play Mode で、遊ぶ人の目から正しく読めることを確かめた（写真と、確認の項目を足した）。配達の箱のプレハブは変えていない
- **2 階のスロットの画面がピンク一色**：画面は入っている（1 階と同じ `Slot.prefab` の Variant）。写真を撮る道具が、2 階の写真だけ画面（Canvas）を出さない設定で撮っていた。出す設定で撮り直した
- 確認：1 人での通し確認 125 項目 OK（通用口の通り抜けを含む）、NPC の確認 18 項目 OK（値札の向きを足した）、歩行確認は配達ゾーンの NG 1 件だけ（前と同じ）、
  EditMode 新しい失敗なし。Play Mode のたびにセーブの控えを取って戻した（ハッシュ一致）
- 重さ（カジノ前）：描画 7.43ms、三角形 1,064,266、描画回数 1,699（前の回は 6.91ms・1,059,010・1,658。描画の時間は回ごとに 0.5ms ほど揺れる）
- 2 人での確認は、まだ実行していない

## 2026/11/24｜カジノ：中の物を丸く／NPC に会話／外観を派手なカジノの形に

ゆせさんの依頼（11/24 03:30）。3 つに分けて、1 つずつ確かめてコミットした。

### 1. 形の作り直し（カジノの中の物）
- 先に、形の決まりを探した。見つかったのは 2026/11/13 のベベルの決まり（部品ごとに強・中・弱。幅は短い辺に対する比率で、上限つき。`RoomiesBevelBuilder`）。
  「緩急」という言葉そのものの記録は、AGENTS.md・PROGRESS.md・Docs・Leica のフォルダのどこにも無かった。今回は、このベベルの決まりと同じ考え方で付けた
- 形を作る道具（`RoomiesCasinoArt.Lp`）の側で、まとめて丸みを付ける形にした。各小物のコードは寸法と色だけ
  - 箱：角を丸める（短い辺の 22%・上限 2.5cm）。1.2cm より薄い板と、伸ばして使う箱（`lp.Sharp`）は角のまま
  - 丸い物（円柱・回転体・丸い天板）：辺の数を倍にして（最低 12）、面をなめらかにつなぐ
  - 角を落とした四角（`Chamfer`）：8 角形から、角丸（角 1 つを 4 つに分ける）へ
  - 多角形の柱（天板・座面・ふち）：上の角に丸み（上限 2cm）
  - 面の向き：となりの面との差が 50 度より小さい所はなめらかにつなぎ、それより急な折れは角のまま残す
- 椅子・ソファ・腰かけ・机は形を作り直した：脚は下へ向けて細く、座面とクッションはふっくら（`lp.Cushion`）、背もたれは上へすぼまって後ろへ反る、ひじ掛けは上が太い
- ブラックジャック台の丸い側は 10 分割 → 24 分割
- 重さ：建物の三角形 22,476 → 56,570。カジノ前の同じ場所で、描画 6.34 → 6.61ms、三角形 958,522 → 1,039,564、描画回数 1,652 → 1,652

### 2. NPC に会話をつける
- 吹き出し `NpcSpeechBubble`（`Assets/_Scripts/Npc/`）：サーバーがせりふを決め、RPC で全員の画面に同じ文を出す。吹き出しはプレハブの `Anchor_Bubble`（ふだんは隠す。実行時には作らない）。
  見ている人のカメラのほうを向く。板は自分で光るので、夜の外でも読める
- 店の人（`CasinoClerk`）：せりふを 3 → 9 種類にして、順番ではなくランダム（前と同じ物は続けない）。鍵を買う流れは前のまま（E で買う）。鍵を売り終わったあとは世間話。
  お金と鍵の案内は、吹き出し（全員）と、話しかけた人の知らせの帯の両方。近くの人のほうへ体を向ける（見た目だけ）
- 3 階に、鍵を売らずに話すだけの店の人（`CasinoClerk_3F`、`sellsFloor = 0`。せりふ 8 種類）と、カウンター（HOST）を足した
- 警察（`SmugglingPolicePatrol`）：紙袋を持っていない人が 3.2m まで近づくと、立ち止まってそちらを向く（状態 `Greet`。最長 6 秒、相手が 4.6m より離れたら巡回へ。次に止まるまで 8 秒あける）。
  `PoliceTalk`（見て E「警察と話す」）で、ランダムなひとこと（8 種類）を吹き出しで言う
- 悪いことをしたときの流れは変えていない：立ち止まっている間も懐中電灯の発見は続き、紙袋を持っている人には話しかける案内を出さない。追いかけている最中は、話しかけに応じない
- 配置ツール：店の人は `Roomies/Casino/2 Build Gimmick Prefabs`、警察は `Roomies/NPC/Build Police Talk`（`Police_Placeholder.prefab` のルートに部品を足すだけ。モデル・巡回・当たり判定は触らない）
- 確認の道具：`Roomies/Casino/Demo/NPC Talk Check (Play Mode)`。17 項目すべて OK
  （吹き出しが出る・せりふが変わる・警察が止まって向く・離れると巡回へ戻る・話しても捕まらない・紙袋を持つと案内が出ない・見つけて追いかけて捕まえる）

### 3. カジノの建物の形
- 3 階建て・エレベーター・中の部屋の配置・外形（x -1.2〜16.8、z -19.6〜-7.8）はそのまま。前への張り出しは、前のひさしと同じ 1.5m まで。左右は出していない
- 足した物（`RoomiesCasinoArt.Facade.cs`、置く所は `RoomiesTownRebuild.CasinoBuilding.cs` の `CasinoFacade`）
  - 正面の両角に丸い塔（半径 0.9m。胴はレンガ、階の境に金の帯とピンクのネオンの輪、てっぺんに白い帯・電球・金の丸屋根・飾り玉）
  - 入口：半円に張り出すひさし（ふちに電球 23 個、下の面が光る）と、その上の金のアーチ（内側にピンクのネオン、中に放射状の飾りと AFTER HOURS の看板）
  - 屋上：角の丸い段を 2 つ積んだ冠と、CASINO の看板の板。段のふちに電球、てっぺんに王冠のネオンと星の飾り 4 つ
  - 軒の縁取り：屋上のふちと、階の境に電球の列
  - 付け柱 4 本（白い柱に金の柱頭）、2 階の窓の日よけ（えんじと白のしま）
- 外したもの：木のひさしと柱、屋上の木の枠の看板、正面の木の柱、正面の角の木の柱
- 新しい絵（テクスチャ）は使っていない。形と、いまある色見本・町の素材（レンガ・塗り壁・木）だけ。マテリアルは 10 個のまま
- 重さ（3 つ全部を入れたあと）：建物の三角形 75,292。カジノ前で、描画 6.91ms、三角形 1,059,010、描画回数 1,658（作業前：6.34ms・958,522・1,652）

### 確認
- 1 人（Play Mode）：通し確認 125 項目 OK、NPC の確認 17 項目 OK、歩行確認は配達ゾーンの NG 1 件だけ（前と同じ）
- EditMode：266 件。Roomies の失敗は前と同じ 13 件。NPC のプレハブの割り当てのテストを足した
- Play Mode のたびに、セーブの控えを取って戻した（ハッシュ一致）。2 つ目のエディタは起こしていない
- 写真：`D:\TK230088\Leica\brain\tmp_roomies_casino_build_20261123\v3_before`（前）・`v3_after`（中）・`v3_facade`（外観）・`v3_npc`（会話）。報告ページは `v3\index.html`

### 残っていること
- 2 人での確認（吹き出し・警察の立ち止まり・スロットとブラックジャックの同期）は、まだ実行していない（メモリを空けてもらってから）
- 壁・床・梁（町の素材の箱）は、角のままの箱。今回は「中の物」と外観だけ
- Leica のフォルダの `art_rules.md` には「少し角の立ったローポリ形状」と書いてあり、今回の依頼（丸く）と合っていない。ファイルは触っていない
- 警察の見た目（青い丸い体）と、店の人の見た目は変えていない

## 2026/11/24｜カジノ：ブラックジャックの点数の札を、めくるのと同時に変える

- 親の伏せ札をめくるとき、点数の札は「めくり終わってから」数え直していた。表が見えているのに「3+?」のままの間（約 0.15 秒）があった
- 半分まで回って表が見えはじめた瞬間に、点数の札を数え直すようにした（`BlackjackTableView.FlipRoutine`）。配る札も同じ（表向きの札は、表が見えた瞬間に足す。伏せ札は置き終わったとき）
- 通し確認に 1 項目足した：めくっている間を毎フレーム見て、「表が上を向いているのに点数が ? のまま」のフレームが 0 であること
- 通し確認の直し（確認の道具の側の誤り）：親の点を、めくった直後ではなく引き終わったあとの並びで比べる。配った時点で 21 の回は、賭け金のチップを見ない
- 確認：Play Mode の通し確認 125 項目 OK（配った時点で 21 の回は 122 項目。その回で出た NG 1 件は上の「チップを見ない」の直しの前のもので、直したあとの通し確認はやり直していない）。
  EditMode 265 件（Roomies の失敗は前と同じ 13 件）。セーブは毎回控えを取って戻した（ハッシュ一致）
- 2 人での確認は、まだ実行していない（メモリを空けてもらってから）

## 2026/11/24｜カジノ：ブラックジャックのモニターの案内を読みやすく

- モニターの下の帯の「EでHIT　RでSTAND」「Eでゲーム開始」を、「[E] HIT   [R] STAND」「[E] ゲーム開始」に変えた
- 原因：「で」の字はフォントに入っている（文字化けではない）。太いフォントの小さな字で、濁点がつぶれて「@」のように見えていた
- 文字の一覧で確かめた：カジノの画面に出す 183 種類の字のうち、MPLUSU-Black・MPLUSU-Bold のどちらにも無いのは ♠♥♦♣ の 4 つだけ。
  この 4 つは予備のフォント（LiberationSans SDF - Fallback）から出る。EditMode テスト `CasinoTextsHaveTheirGlyphs` を足して見張る
- 確認：Play Mode でコマ送りの写真を撮り直し、モニターの字を拡大して見た。EditMode 265 件（Roomies の失敗は前と同じ 13 件）。セーブは控えを取って戻した（ハッシュ一致）
- 2 人での確認は、まだ実行していない（メモリを空けてもらってから）

## 2026/11/24｜カジノ：スロットの画面を演出つきに、ブラックジャックは台の上の実物のカードに

ゆせさんの依頼（11/24 00:32）。確率と配当は変えていない（演出は見た目と音だけ）。

### スロット（全部の台。`Slot.prefab` と、その Variant の `Slot_2F`）
- 画面を作り替えた：3 本のリール（見えるのは 3 段。真ん中の段が当たりのライン）が回って、左・中・右の順に止まる
- リーチ：左と中がそろい、その絵が BAR・王冠・7 のとき。まわりが暗くなり、光が走り、右のリールがゆっくり止まる（外れるときは、そろうはずの絵が 1 つずれて止まる）。
  チェリーとベルは、そろっても普通の速さで止める（当たりの半分以上がこの 2 つなので、毎回じらすとテンポが落ちる）
- 当たりの大きさで演出が変わる：小（チェリー・ベル）＝ラインが光る／中（BAR）＝ WIN のロゴときらめき／大（王冠）＝フラッシュ・放射状の光・BIG WIN・コイン 12 枚／
  7 ぞろい＝フラッシュ 3 回・JACKPOT → FEVER・コイン 24 枚。当たりの額は数字が回って増える。フィーバー中は背景が変わる
- 筐体のランプ（画面の左右に 4 つずつ）：待機中はゆっくり流れ、回転中は速く、リーチは互い違い、当たりはいっせいに点滅
- 音 15 本を足した（計算で作る。`ArtSource/Casino/Audio/make_casino_sfx.py`）：回しはじめ・回転・止まる音（左中右で高さが違う）・リーチ・リーチ外れ・外れ・当たり 4 段・コイン・数字の音
- 作り：`SlotScreen`（見た目だけ）を足し、`SlotMachine` から実行時の UI 生成（`PreparePresentation` など）を消した。画面の部品はすべてプレハブの `Anchor_Screen` の中
  （`RoomiesCasinoBuilder.SlotScreen.cs` が置く）。ランプは `Anchor_Lamps`
- **変わった所（遊ぶテンポ）**：1 回の長さは、外れ・小当たりが約 1.5 秒（前と同じ）。リーチは +1.8 秒、当たりの演出のあいだ（小 0.9・中 1.3・大 2.2・7 ぞろい 3.4 秒）は次の回を回せない。
  配当が口座に入るのは、前と同じくリールが止まった時点
- シンボルの名前（見た目だけ）：チェリー・ベル・BAR・王冠・7（前は チェリー・STAR・BAR・GEM・7）。重みと配当は同じ

### ブラックジャック（全部の台。`BlackjackTable.prefab` と Variant の `_2F`・`_3F`）
- 台の上に実物のカードが置かれる：靴（シュー）から滑ってきて、表向きに置かれる。親の 2 枚目は伏せ札で、親の番にめくる。終わると捨て札の箱へ片付く
- 点数は、台の上の小さな札（遊ぶ人の分と親の分）。置き終わった札だけで数える（伏せ札は「6+?」のように出す）
- チップ：賭け金の段に合わせた山が置かれる。ダブルダウンは隣にもう 1 山。勝つと親のチップ入れから払い戻しの山が滑ってくる。負けると賭け金の山が親のほうへ下がる
- 上のモニターは補助だけ（賭け金と結果）。カードの並びは出さない
- 同期：カードの並び（1 枚 1 文字）を NetworkVariable で全員に配る（`playerCardsNet`・`dealerCardsNet`）。あとから入った人・階の出し入れで表示が戻った人は、その時点の並びにそろえる
- **変わった所（サーバーの流れ）**：前は、スタンドした瞬間に結果とお金が確定していた。いまは「親の番」（`DealerTurn`）を挟み、伏せ札をめくって引く動きのぶん（1 枚あたり 0.34 秒＋0.35 秒）だけ待ってから確定する。
  勝ち負けと額は、スタンドした時点で決まっている（待っている間に変わらない）
- 作り：`BlackjackTableView`（見た目だけ）を足した。カード 16 枚・チップの山・点数の札は、プレハブに置いてあり、実行時には作らない（`RoomiesCasinoBuilder.BlackjackCards.cs`）
- カードの絵：52 枚＋裏面を 1 枚の絵に（`Assets/_Art/Casino/casino_cards.png`。マテリアル `casino_cards` を 1 つ足した）

### 絵
- スロットのシンボル・背景・光・コイン・ロゴ、トランプは、いまはコードで描いた絵（`ArtSource/Casino/Screen/make_casino_screen_art.py`）
- Codex に頼んだ絵（15 枚。依頼は `D:\TK230088\Leica\brain\tmp_roomies_casino_art2_20261124\REQUEST.md`）は、まだ届いていない。
  届いたら `ArtSource/Casino/Screen/codex/` に置いて、作り直すと差し替わる（`ArtSource/Casino/Screen/README.md`）

### 確認
- 1 人（Play Mode）：`Roomies/Casino/Check` 124 項目すべて OK（台の上のカード・伏せ札・点数の札・チップ・片付け、スロットのリールが動いて止まる、を足した）
- EditMode：264 件。Roomies のテストは前と同じ 13 件の失敗、新しい失敗なし（スロットとブラックジャックの割り当て・点数の数え方・音のテストを足した）
- 重さ：カジノ前の同じ場所で、スロットの画面とランプを切ったときとの差は 描画 +0.13ms・描画回数 +46（`Roomies/Casino/Demo/Perf - Slot Screen Cost`）
- コマ送りの写真：`Roomies/Casino/Demo/Capture Slot Frames`・`Capture Blackjack Frames`（Play Mode）
- **2 人での確認は、やり直せていない**。確認の道具には手順を足した（ブラックジャックのカードと、スロットの止まった絵が、2 人の画面で同じか）が、実行していない。理由は下
- **音は耳で聞いていない**

### Unity が落ちた件（11/24 01:45）
- 2 人での確認のために Play Mode に入った直後、Player 2（2 つ目のエディタ）が「Fatal Error! Could not allocate memory: System out of memory!」で落ち、メインのエディタも同時に消えた
- PC 全体のメモリの予約が上限近くまで埋まっていた（上限 123GB のうち空き約 10GB。Unity のほかに多くのアプリが動いている）。今回のコードの書き換えが直接の原因ではない。
  18:38 の 1 回目（配置ツールの無限呼び出し）とは別の原因
- エディタを起動し直し、「Recovering Scene Backups」は Yes（控えを残す）。セーブは無事（控えとハッシュが一致）
- 同じ原因でまた落ちる見込みが高いので、Player 2 は起こしていない。2 人での確認は、メモリに余裕があるときに実行する

### 残っていること
- 2 人での確認（上のとおり）、Steam 経由・3 人以上・ビルドした実行ファイル
- Codex の絵が届いたら差し替える。音を聞いて、合わなければ数字を直す
- ハイ＆ローのカードは、まだ文字の表示（今回の依頼の外）。同じトランプの絵を使える
- `Assets/_Recovery/` に控えが増えた（コミットに入れていない。消していない）

## 2026/11/23｜カジノ 仕上げ：マテリアル 10 個・照明の白飛び・音・ブラックジャックの画面・同期

ゆせさんの「残りも直す」（11/23 22:56）を受けて、段階 8 の「残っていること」を直した。

### 1. マテリアルを 17 個 → 10 個
- 模様のいらない箱を、町の素材（三方向から貼る型の子）からアトラスの色見本へ寄せた：腰の板（`wood`）、足元の石と床の板の縁（`stone`）、3 階の壁の布（`wall_purple`）、
  スロットの上の光る線（`pink`）、外から見た窓の明かり（`window_glow`）。天井の板と屋上の看板の板は、梁と同じ `town_casino_timber` に
- 作り方：建物を組むときは `Swatch("色")` の目印のマテリアルを付け、最後に `ApplySwatches` が「色見本の UV の箱」（`CasinoMeshes.asset` の `box_色`）と
  `casino_atlas`（光る物は `casino_atlas_glow`）に替える（`RoomiesTownRebuild.Casino.cs`）
- 残った 10 個：`casino_atlas`・`casino_atlas_glow`・`casino_neon`・`casino_window_glass`・`town_casino_brick`・`brick_floor`・`carpet`・`plank`・`plaster`・`timber`
- 使わなくなった町の素材のファイル（`town_casino_wainscot` など）は消していない
- 変わった所：腰の板の木目がなくなった（1 色になった）。同じ角度の写真では、ほぼ見分けがつかない

### 2. 吊り照明の白飛び
- 原因は、傘の内側の面のすぐ下（0.2m）に置いた強い明かり。面が近すぎる明かりで真っ白になっていた
- 明かりを傘の中（内側の面より上）へ移した（`Pendant`）。面は自分の光る色だけになり、暖色のクリーム色に見える。部屋の明るさはほぼ同じ
- 内側の面の色は、電球より暗い橙（色見本 `lamp_under`）にした

### 3. 音（12 本。`Assets/Resources/Audio/casino/`）
- すべて計算で作った（`ArtSource/Casino/Audio/make_casino_sfx.py`。録音や外部の素材は使っていない。乱数の種は固定で、何度実行しても同じ音）
- エレベーター：`elevator_close`・`elevator_open`（扉）、`elevator_move`（動いている間のうなり 2.5 秒）、`elevator_ding`（到着のチン）
- ルーレット：`roulette_spin`（玉が転がる 6 秒）、`roulette_stop`（玉が止まる）、`chip`（賭けたとき）
- ハイ＆ロー：`card`（めくる）、`cash`（受け取る）。チンチロ：`dice`（どんぶりの中で転がる）。共通：`win`・`lose`
- 音量表（`SfxLevelsBuilder.cs`）と `Resources/Audio/README.md` に追記。スロットとブラックジャックは前からの音のまま
- **耳では聞いていない**（波形の大きさと、ファイルがあることだけ確認。EditMode テスト `CasinoSoundsExist`）

### 4. ブラックジャックの画面
- 実行時に作るのをやめ、プレハブの `Anchor_Display`（ワールド空間の Canvas）として置いた。参照は `BlackjackTable` のインスペクターに割り当て（名前で探さない）
- 組み立ては `BlackjackTable.EditorBuildUI()`（`#if UNITY_EDITOR`）。`Roomies/Casino/2 Build Gimmick Prefabs` が呼ぶ
- 置く所を、遊ぶ人と台の間（台を隠していた）から、親の側の上へ移した（`RoomiesCasinoBuilder.Tables.cs`）
- 結果の演出の角丸の板は、保存できる絵 `Assets/_Art/UI/RoomiesPanel.png` を使う
- `2 Build Gimmick Prefabs` のあとは `3 Place In Open Scene` も実行する（しないと、階ごとの出し入れの参照が古いままになる。今回これで 1 回 NG が出た）

### 5. 既知の同期の問題（UI のシーンが 2 つ届く）
- `HostSceneReady`（`Assets/_Scripts/Network/`）を足した：ホストが本編と、UI のシーン（GameRoomUI）の両方を読み込み終わったときに 1 回だけ知らせる
- `SteamLobby` は、これを待ってから `GameStarted=1` を出す（前は本編だけ）。UI が来ないときは 15 秒で待つのをやめる（`uiSceneWaitSeconds`）
- 測った値：ホストの読み込みは 本編 2.3〜2.5 秒、そのあと UI まで約 0.3 秒。クライアントの接続は、同じ PC の中でも 3〜4 秒かかる
- 直す前の合図（本編だけ読み込んだ時点）でも、今回の環境では失敗を再現できなかった。最初に見つけた失敗は「本編の読み込みの最中」に入ったもので、
  ふつうの開始の流れでは起きない。直したのは「合図の直後の約 0.3 秒」のすき間
- **Steam の本当の開始の流れ（ロビー → 開始）では確かめていない**

### 確認
- 1 人（Play Mode）：`Roomies/Casino/Check` 109 項目すべて OK。歩行確認 28 OK・1 NG（配達ゾーン。前と同じ）。前からある仕組みの確認も通った
- 2 人（ホスト＋Player 2、同じ PC の中）：ホスト 14・クライアント 18 項目すべて OK（直したあとの合図で。直す前の合図でも OK）
- EditMode：261 件中 247 成功・13 失敗（前と同じ 13 件）
- 重さ（カジノ前）：描画 5.82ms、三角形 958,832、描画回数 1,633（段階 7：5.60ms・955,984・1,644）
- Play Mode の前後で、ホストのセーブは毎回控えを取って戻した（ハッシュ一致）。Player 2 は止めてある
- 写真：`D:\TK230088\Leica\brain\tmp_roomies_casino_build_20261123\fin_before`（前）・`fin_mat`（マテリアルのあと）・`fin_lamp`（照明のあと）・`fin_final`（最後）

### そのほか
- main：ゆせさんの指示（11/23 23:16）で、origin/main を段階 8 まで（cd23889）へ早送りした（force なし）。この仕上げの分は作業ブランチだけにある
- 気づいたこと：スクリプトを読み込み直すたびに、エディタで `TMP_SubMeshUI` の NullReferenceException が 6 件出る。開いている GameRoomUI の `UI_DayScreens` の文字の子（保存されていない物）から出ていて、
  カジノの物ではない（ブラックジャックの画面の下には無い）。実行には影響しない。直していない
- 未確認：Steam 経由・3 人以上・ビルドした実行ファイル

## 2026/11/23｜カジノ 段階8：2 人での確認（ホスト＋クライアント）と仕上げ

- 2 人での確認の道具を足した：`Assets/_Scripts/Editor/RoomiesCasinoNetTest.cs`（エディタ専用）
  - メインのエディタがホスト、Multiplayer Play Mode の Player 2 がクライアント。`Roomies/Casino/Net Test/Activate Player 2`・`Deactivate Player 2` で起こす／止める
  - `Temp/RoomiesCasino/net/run.flag` があるときだけ、Play Mode に入ると自動で動く。その間だけ Steam の代わりに同じ PC の中でつなぐ（UnityTransport 127.0.0.1:7788。シーンには保存しない）
  - 2 つのエディタは、同じフォルダに置く合図のファイルで足並みをそろえる。結果は `host.txt`・`client.txt`
- 確認した内容（2 回続けて、ホスト 14 項目・クライアント 18 項目すべて OK）
  - 途中参加：ホストが町に入ってからクライアントが入る。鍵 0 本・1 階だけ開いている状態が見える
  - 2 人が同時に 2 階の鍵を買う → 引かれるのは 1 回ぶん（3,000）だけ。2 人が同時に鍵を挿す → 開くのは 1 回だけ
  - 2 人が同時に 2 階のボタンを押して一緒に乗る → 2 人とも 2 階の箱に着く。クライアントの画面に 2 階の中が出る
  - 同じ回のルーレットに 2 人で賭ける → 赤に 200、結果と払い戻しが両方の画面で合う
  - クライアントだけが 3 階の鍵を買って上がる → ホストは 2 階に残る。ホストからクライアントが 3 階に見える
  - クライアントが抜けて、その間にホストが箱を 2 階へ呼ぶ → 入り直したとき、鍵 2 本・3 階まで開いている・箱は 2 階・2 階の扉が開き 1 階の扉は閉じている・共同口座の額がホストと同じ
- 確認の道具：`Roomies/Casino/Stand/...`（写真用に各階へ立つ）を `RoomiesCasinoBuilder.Check.cs` に足した
- EditMode：260 件中 246 成功・13 失敗（前と同じ 13 件。新しい失敗なし）。実行時のコードは段階 7 から変えていないので、`Roomies/Casino/Check` と歩行確認は段階 7 の結果のまま（やり直していない）
- Play Mode の確認の前後で、ホストのセーブは毎回控えを取って戻した（ハッシュ一致）。Player 2 は止めてある

### 既知の問題（カジノの作業とは別。今回は直していない）
- **ホストがシーンを読み込んでいる最中にクライアントがつながると、クライアントで GameRoomUI が 2 つ読み込まれ、同期が止まる**
  - 症状：クライアントのログに `Server Scene Handle already exist! Happened during scene load of GameRoomUI`（NGO の例外）と「ゲーム中のUIシーンが2つ読み込まれています」。
    ホストからは参加済みに見えるが、クライアントは町の物が届かず（Deferred OnSpawn の警告が続く）、入れない
  - 見つけた場面：2 人での確認で、ホストが `LoadScene("GameRoom")` を呼んだ約 4 秒後（読み込みの途中）にクライアントをつないだとき。ホストが町に入りきってからつなぐと起きない
  - 本当のプレイで起きるか：`SteamLobby` は、ホストが GameRoom を読み込み終わってから開始を知らせる（`OnHostSceneLoaded` → `GameStarted=1`）ので、GameRoom の読み込み中にはつながらない。
    ただし GameRoomUI は GameRoom が終わった次のフレームから追加で読み込む（`GameUISceneLoader`）ので、開始の知らせの直後のこの短い間にクライアントの接続が終わると、同じ状態になりうる
  - 分かっていないこと：テストで当たったのが GameRoom の読み込み中か UI の読み込み中かは切り分けていない。Steam 経由では再現していない（Steam の P2P は接続に時間がかかるので、当たる頻度も分からない）
  - 直すなら：UI のシーンも読み込み終わってから開始を知らせる（`OnLoadComplete` で GameRoomUI を待つ）のが候補
- 2 人を同じ場所へ瞬間移動で重ねると（確認の道具でエレベーターの箱の中に 1m 間隔で置いたとき）、片方が箱の奥の壁の外へ押し出されることがあった。歩いて乗るぶんには重ならないので、
  確認の道具の立ち位置を離して避けた。ふつうの操作で起きるかは未確認

### 残っていること（段階 1〜8 を通して）
- 未確認：Steam 経由の 2 人プレイ（今回は同じ PC の中の接続）、3 人以上、ビルドした実行ファイルでの確認
- ブラックジャックのカードの表示（`RuntimeDisplay`）は、まだ実行時に作っている。音は、いまある音（スロット・ブラックジャック・扉）を仮に使っている
- マテリアルは 17 個（計画の目標 10 個以下に届いていない）。吊り照明の下の面が少し白く飛ぶ
- `Assets/_Recovery/`（18:38 にエディタが落ちたときの、シーンの控え）はコミットに入れていない。消していない

## 2026/11/23｜カジノ 段階7：ハイ＆ロー（2 階）とチンチロ（3 階）

- ハイ＆ロー `HiLoTable`（`Assets/_Prefabs/Casino/HiLoTable.prefab`、2 階の右寄り）：次のカードが上か下かを当てる。1 台につき 1 人ずつ
  - 操作：E ではじめる（賭け金 100／500／1,000）→ E = 上、R = 下 → 当たるたびに手持ちが増え、F で受け取る。最大 5 回。外れると 0。同じ数字は外れ
  - 倍率は「当たりにくい向きほど大きい」。どの向きでも 1 回ごとの戻る割合は 99.5%（`stepReturnRate`）。1 回で受け取ると 99.5%、5 回続けると約 97.5%
  - 自分の番で 25 秒なにもしないと、その時点の手持ちを自動で受け取る（台がふさがったままにならないように）
- チンチロ `ChinchiroTable`（`ChinchiroTable.prefab`、3 階の右寄り）：どんぶりにサイコロ 3 つ。E を押すだけ。役が出るまで最大 3 回ふる
  - 戻る倍率（賭け金を含む）：ピンゾロ 10 倍、ゾロ目 5 倍、シゴロ 3 倍、6 の目 2 倍、5 の目 1.5 倍、4 の目 1.25 倍、それ以外（3 の目以下・ヒフミ・目なし）は 0。賭け金 500／2,000／5,000
  - 戻る割合の期待値 100.7%（216 通りの出目から計算。`ChinchiroTable.ExpectedReturn()`）。サイコロは軸（`Pivot_Die_1〜3`）だけを動かす
- 決まりは計算だけのクラス（`HiLoRules`・`ChinchiroRules`）に分けた。お金は `CasinoBet`／`CasinoPayout`（おねがいは勝った額だけ数える）
- 操作の 3 つ目（F）を `CasinoGame.Tertiary` として足した（`PlayerInteract.TryCasinoGameTertiary`。台を見ていないときは、ふつうの「持つ」）
- 見た目：どちらも 1 つのメッシュ（`RoomiesCasinoArt.Games.cs`）。建物の側は、ハイ＆ローの敷物と吊り照明、チンチロの吊り照明を足し、
  2 階・3 階の吊り照明を上げた（立て札のすぐ上に電球があり、看板が白く飛んでいた）
- 階ごとの戻る割合（まとめ）：1 階 スロット 96.2%・ブラックジャック 97.6%／2 階 ルーレット 97.3%・スロット 97.8%・ハイ＆ロー 97.5〜99.5%・ブラックジャック 98.9%／
  3 階 ルーレット 97.3%（赤黒などは 100%）・チンチロ 100.7%・ブラックジャック 101.2%
- 確認：Play Mode（ホスト 1 人）`Roomies/Casino/Check` 109 項目すべて OK（ハイ＆ローは当たり・受け取り・外れ、チンチロは 2 回ふって決まりどおりの払い戻し）。
  歩行確認 28 OK・1 NG（配達ゾーン。作業前と同じ）、前からある仕組みの確認も通った。重さ（カジノ前）：描画 5.60ms、三角形 955,984、描画回数 1,644
- EditMode：カジノのテスト 15 件は成功。Roomies のテストは前と同じ 13 件の失敗、新しい失敗なし
- 写真：`D:\TK230088\Leica\brain\tmp_roomies_casino_build_20261123\stage7\`
- 未確認：2 人以上での通信（段階 8）。音は、いまある音（スロット・ブラックジャック・物を置く音）を仮に使っている

## 2026/11/23｜カジノ 段階6：ローポリの見た目（木とレンガ・暖色の吊り照明・ピンクのネオン）

参考画像（`tmp_roomies_style_20261123/casino.jpg`）の「溜まり場のカジノ」に合わせて、建物・小物・ギミックの見た目を作り直した。絵は Codex 製（`tmp_roomies_casino_textures/`）。

### 作り方（部屋の小物と同じ）
- 小物とギミックは「物 1 つ = メッシュ 1 つ」（`RoomiesCasinoArt*.cs`。面ごとに頂点を分けた角の立った形。`Assets/_Art/Casino/CasinoMeshes.asset`）
- 色と絵は 1 枚のアトラス `Assets/_Art/Casino/casino_atlas.png`（2048。色見本 54 色＋ルーレットの賭ける場所・盤・ブラックジャックのフェルト・スロットの飾り・垂れ幕）。
  マテリアルは `casino_atlas`・`casino_atlas_glow`（光る面）・`casino_neon`（王冠とトランプの印のネオン。線の絵を切り抜いて光らせる）・`casino_window_glass`
- 元の絵は `ArtSource/Casino/`（取り込まない）。レンガの床と敷物のタイルは `Assets/_Art/Restyle/Textures/Tiles/`（`floor_brick`・`carpet_suits`）
- 壁・床・梁は町の素材（三方向から貼る型の子 `town_casino_*`）の箱で組み、グループごとにまとめる。ベベルはかけていない（BevelMeshes.asset を書き換えないため）

### 建物
- 外観：レンガの壁に木の柱と帯、通り側の窓（2 階 4 つ・3 階は大きな窓 3 つ。本当に透ける）、木のひさしと電球の列、王冠のネオン、紫の垂れ幕、屋上にネオンの文字 CASINO
- 中（3 つの階とも）：木の梁と柱、腰の板、塗り壁、吊り照明。1 階はレンガの床・バー・ひと休みのソファ・立ち飲みの机・奥の壁に王冠のネオン。
  2 階は板の床・ルーレットの大きな敷物・窓の下のソファ・HIGH ROLLERS のネオン。3 階は紫の布張りの壁・夜景の窓の前のソファ・VIP のネオン
- 窓：上の階の中身はその階にいる人の画面でだけ出すので、外から見たときは窓のすぐ内側に暖色に光る板を出す（`Town casino 2F windows`・`3F windows`。`CasinoFloorVisibility` の「その階にいないときだけ出す物」）
- ソファ・低い机・丸い机・植木・カウンターには、通れない当たり判定を足した

### ギミックの見た目と、プレハブの組み直し
- スロット（`Slot.prefab`）：ルートに NetworkObject・SlotMachine・台を選ぶ当たり判定、`Visual` に筐体、`Anchor_Screen` に画面、の形に組み直した。
  前は仕組みの部品が見た目から約 4.9km 離れた所にあり、音もそこから鳴っていた（`RoomiesCasinoBuilder.Tables.cs`。シーンの 3 台は名前を `Slot_1F_A〜C` にして置き直した）
- ブラックジャック台：`Visual` の中身を 1 つのメッシュに（フェルトは絵）。古い表示を切った部品は消し、当たり判定はルートの箱 1 つに
- ルーレット：賭ける場所は絵のマスに合わせた当たり判定（文字の部品 46 個と色のマスはやめた）。絵にある「2:1」の列にも賭けられるようにした（`Column1〜3`。3 倍・97.3%。賭ける場所は 49 個）
- エレベーター・店の人：1 つのメッシュに。店の人は緑のひさしと蝶ネクタイの丸いキャラ（Bob とは別）
- 古い道具 `Rebuild/3b`・`3c`（箱と円柱で筐体と台を組む）は消した

### 数（`Roomies/Casino/Stats`）
- 建物（3 階ぶん・小物こみ）：描く物 90・三角形 22,228（前は 1 階だけで 123,642）。素材 17 種（設計の目標 10 以下には届いていない。壁・床・梁の素材の型の子が 10）
- スロット 366 三角形（前 約 1,660）、ブラックジャック台 628（前 約 2,876）、ルーレット 2,150（チップ 49 個こみ）、エレベーター 2,460（3 階ぶん）、店の人 416
- 重さ（カジノ前・1 回の計測）：描画 5.01ms → 5.94ms、三角形 1,279,204 → 955,962、描画回数 1,961 → 1,641（描画時間は計測ごとのばらつきが大きく、差は読めない）

### 確認
- Play Mode（ホスト 1 人）`Roomies/Casino/Check`：93 項目すべて OK。歩行確認 28 OK・1 NG（配達ゾーン。作業前と同じ。1 回だけ別の道すじが NG になったが、2 回やり直して再現しなかった）。
  前からある仕組みの確認（1 階のスロット 3 台・ブラックジャック・通用口・牢屋）も通った
- EditMode：カジノのテスト 11 件は成功。Roomies のテストは前と同じ 13 件の失敗、新しい失敗なし
- 写真：`D:\TK230088\Leica\brain\tmp_roomies_casino_build_20261123\stage6c\`

### 起きたこと（正直な記録）
- 18:38 にエディタを落とした。家具に当たり判定を足す書き換えを正規表現でまとめて行ったとき、植木と丸い机を置く関数が自分自身を呼ぶ形になり、
  `Rebuild/3 Casino` の実行で呼び出しが積み上がって Unity が終了した。プレハブを保存する前だったのでアセットは無事。18:51 に同じプロジェクトで起動し直した。
  起動時の「Recovering Scene Backups」は Yes（控えを残す）を選び、`Assets/_Recovery/0 (10).unity`・`1 (1).unity` ができた（18:11 の Play Mode の控え。コミットには入れていない）
- 起動し直したあと、UnitySkills の口が 8090 から 8091 に変わった

### 未確認・残り
- ブラックジャックの画面（`RuntimeDisplay`）は、まだ実行時に作っている
- 上の階の台の画面・音・朝の見た目は、Play Mode の画面では見ていない（写真は編集画面の明かりで撮ったもの）
- 2 人以上での通信（段階 8）

## 2026/11/23｜カジノ 段階5：ルーレット、「今日のおねがい」は勝った額だけ数える

### ルーレット（2 階・3 階）
- `RouletteTable`（`Assets/_Prefabs/Casino/RouletteTable.prefab`、3 階は Variant の `RouletteTable_3F`）。何人でも同じ回に賭けられる
- 流れ：最初の 1 枚が置かれると締め切りまで 12 秒 → 盤が回る 6 秒 → 結果と払い戻し 4 秒 → 次の回
- 操作：賭ける場所を見て E でチップを 1 枚、ホイールでチップの額、R で自分のチップを下げる（締め切りまで）
- 賭ける場所 46 個（数字 0〜36、赤・黒・奇数・偶数・1〜18・19〜36、1〜12・13〜24・25〜36）。プレハブに置いた当たり判定（`RouletteSpot`）
- 戻る倍率（賭け金を含む）：数字 36 倍、3 つ分け 3 倍、赤黒など 2 倍。どれも戻る割合 97.3%（`RouletteRules`。通信を使わない計算だけのクラス）。
  3 階は「0 が出たら、2 倍の賭けは賭け金が戻る」ので、その賭けだけ 100%
- 2 階：チップ 100／500／1,000、1 人 1 回 5,000 まで。3 階：500／2,000／5,000、25,000 まで
- お金：賭けた時点で共同口座から引き（理由 `CasinoBet`）、結果のあとに人ごとにまとめて戻す（`CasinoPayout`）。結果はその人だけに知らせの帯で出す
- 見た目：盤（`Pivot_Wheel`）と玉は全員の画面で同じ結果に止まる（サーバーの時計で始まりをそろえる）。チップの山は賭けのある場所だけ出す。見た目は仮（段階 6 で作り直す）
- 新しいゲームの共通の形 `CasinoGame`：`PlayerInteract` は、見ている物の親にこの型があれば、案内・E・R・ホイールを渡すだけ（ハイ＆ロー・チンチロもこれを使う）

### 「今日のおねがい」（Leica 経由のゆせさんの指示）
- 「◯円稼ぐ」「ギャンブルで◯回勝つ」は、払い戻しそのものではなく、賭け金を引いた差（勝った額）だけを数えるようにした。
  `SharedMoneyManager.TryAdd` に `stake`（もとになった賭け金）を足し、スロット・ブラックジャック・アーケード・ルーレットが渡す。
  引き分けや賭け金と同じ額の当たりは、稼ぎにも勝ちにも数えない。配達などはこれまでどおり全額

### そのほか
- `Blackjack/SETUP.md`：ダブルダウンと上の階の Variant を書き足し、「子のモデルは消してよい」「画面は実行時に作る」の説明をいまの実態に合わせた

### 確認
- Play Mode（ホスト 1 人）`Roomies/Casino/Check`：93 項目すべて OK。ルーレットは、場所を見られるか（手前・奥・右端・0）、置く・額を替える・下げる・上限・締め切り後は置けない・
  決まりどおりの払い戻し・次の回の片付け、3 階の台。おねがいは、引き分け 0・勝ち 500・負け 0・配達は全額・勝ちの回数
- EditMode：カジノのテスト 11 件は成功（ルーレットの戻る割合・盤の数字・プレハブの 46 か所）。Roomies のテストは前と同じ 13 件の失敗、新しい失敗なし
- 写真：`D:\TK230088\Leica\brain\tmp_roomies_casino_build_20261123\stage5\`
- 未確認：2 人以上で同じ回に賭ける通信（段階 8 で確かめる）。ルーレットの音は、いまあるスロットの音を仮に使っている

## 2026/11/23｜カジノ 段階4：階ごとのレート（上の階の台）

- 上の階の台は、1 階の台のプレハブの Variant（`Assets/_Prefabs/Casino/Slot_2F`・`BlackjackTable_2F`・`BlackjackTable_3F`）。数値だけが違う（`RoomiesCasinoBuilder.Rates.cs` の表）

  | 階 | 賭け金 | スロット | ブラックジャック |
  |---|---|---|---|
  | 1 | 10／50／100 | 96.2% | 97.6% |
  | 2 | 100／500／1,000 | 97.8%（宝石の重み 5→6、配当は 100R あたり） | 98.9%（ダブルダウンあり） |
  | 3 | 500／2,000／5,000 | 置いていない | 101.2%（ダブルダウンあり・ブラックジャックは賭け金の 3 倍が戻る） |

  ブラックジャックの割合は最善の打ち方のとき。計算は `Docs/casino_20261123/ev.py`（カードは無限・親は 17 以上で止まる、のいまの決まりで計算）
- ブラックジャックのダブルダウン（`BlackjackTable.allowDoubleDown`）：最初の 2 枚のときだけ、持つキー（F）で賭け金を倍にして 1 枚だけ引く。
  払えないときは何も変わらない。1 階の台は切ってある。操作の案内に「F DOUBLE」が出る（`PlayerInteract.TryDoubleBlackjack`）
- シーン：2 階にスロット 2 台（1 階の入口側の 2 台の真上）とブラックジャック 1 台、3 階にブラックジャック 1 台。
  上の階の台の見た目（筐体・画面・台の飾り）も、その階にいるときだけ出す
- 前からある `Town/Gimmick Check` は 1 階の台だけを見るようにした（上の階は `Roomies/Casino/Check`）
- 確認（Play Mode・ホスト 1 人）：`Roomies/Casino/Check` 61 項目すべて OK（段階 3 の 41 項目に、フィーバーの賭け金の固定・2 階のスロット・ダブルダウン・3 階の台を足した）。
  歩行確認 28 OK・1 NG（配達ゾーン。作業前と同じ）、`Town/Gimmick Check` は作業前と同じ結果
- 重さ（カジノ前・1 回の計測）：描画 5.01ms → 5.92ms、三角形 1,279,204 → 1,309,958、描画回数 1,961 → 2,238。
  増えたのは、エレベーターと店の人の仮の見た目（箱と円柱の寄せ集め約 300 個）。段階 6 で 1 つのメッシュにまとめる
- EditMode：カジノのテスト 7 件は成功。Roomies のテストは前と同じ 13 件の失敗、新しい失敗なし
- 写真：`D:\TK230088\Leica\brain\tmp_roomies_casino_build_20261123\stage4\`
- 未確認：2 人以上での通信。「今日のおねがい」の「◯円稼ぐ」は払い戻しの額をそのまま数えるので、上の階の台では 1 回で達成してしまう（前からの数え方。直すかは未定）

## 2026/11/23｜カジノ 段階3：鍵・店の人・エレベーター

- 鍵の持ち主 `CasinoAccess`（GameRoom に 1 つ）：買った鍵の数と挿した鍵の数を全員で共有する。行ける階は 1 + 挿した数。サーバーだけが変える
- 値段は GameBalance（`casinoKeyPrice2F` 3000、`casinoKeyPrice3F` 10000）。共同口座から `TrySpend`（理由 `CasinoKey`）。同時に 2 回押しても 1 回しか引かれない
- 店の人 `CasinoClerk`（`Assets/_Prefabs/Casino/CasinoClerk.prefab`）：1 階の両替所（2 階の鍵）と 2 階のカウンター（3 階の鍵）に 1 人ずつ。
  見て E で買う。ひとことは知らせの帯で出す（会話の画面は作っていない）。見た目は新しい仮のキャラ（Bob の形や素材は使っていない）
- エレベーター `CasinoElevator`（`CasinoElevator.prefab`）：箱は動かさず、扉を閉めている間（約 3.7 秒）に、箱の中の人を行き先の階の箱の同じ位置へ移す
  （`PlayerSpawnSync.ServerTeleport`。持っている荷物は一緒に移す）。階ごとに、引き戸 2 枚・外の呼びボタン・中の行き先ボタン 3 つ・鍵穴・階数のランプ
- ボタン `CasinoElevatorButton`：鍵のない階は「◯階（鍵が必要）」と出て動かない。鍵穴は、挿していない鍵があるときだけ使える。降りるのは自由
- セーブ：`RoomiesSaveData` に `casinoKeysBought`・`casinoKeysUsed` を足した（版は上げていないので、前のセーブはそのまま読める）。`RunSaveManager` が保存と「続きから」の反映を行う
- 配置：`Roomies/Casino/2 Build Gimmick Prefabs`、`3 Place In Open Scene`（鍵の持ち主・エレベーター・店の人 2 人をシーンの直下に置く）。
  建物の側は、店の人の踏み台（高さ 0.45m）と 2 階のカウンターを足した
- 確認（Play Mode・ホスト 1 人）：`Roomies/Casino/Check (Play Mode)` で 40 項目すべて OK
  （お金が足りないと買えない → 買う → 2 回押しても 1 回ぶん → 鍵なしでは動かない → 鍵を挿す → 2 階へ → 歩いて出る → 3 階の鍵 → 3 階へ → 窓の壁で止まる →
  1 階へ降りる → 2 階から呼ぶ → 階ごとの表示の切り替え → セーブに鍵が入る）。`Check - Continue With Keys` で「続きから」に鍵が戻ることも確かめた
- EditMode：カジノのテスト 5 件は成功。Roomies のテストは前と同じ 13 件の失敗、新しい失敗なし
- 写真：`D:\TK230088\Leica\brain\tmp_roomies_casino_build_20261123\stage3\`
- 未確認：2 人以上での通信（途中参加・2 人同時の操作）。エレベーターの音は、いまある扉の音と決定音を仮に使っている

## 2026/11/23｜カジノ 段階2：3 階ぶんの箱を置く（仮の中身）

- 建物を 3 階建てにした（`RoomiesTownRebuild.CasinoTower.cs`）。幅と奥行きは前のまま（x -1.2〜16.8、z -19.6〜-7.8）。
  床の上面／天井：1 階 0.118／4.4（前のまま）、2 階 4.9／8.3、3 階 8.8／12.6、屋上 13.05、笠木 13.4。屋上の看板 CASINO は上へ移した
- 町のプレハブのグループ：「Town casino」（外壁・床の板・屋根・窓と 1 階の中身）、「Town casino 2F」「Town casino 3F」（上の階の中身。いまは仮の床・壁・天井・明かりだけ）
- 当たり判定：外壁（高さ 13.4m まで）、床の板 2 枚と屋根、通り側の窓は壁と同じ 1 枚
- 1 階の変更：奥のソファと植木 1 つを外した（エレベーターが入る x 9.5〜12.3、z 〜-17.1）。両替所の格子と窓を外し、当たり判定をカウンターの高さまでにした（店の人が立つ）
- 階ごとの表示の切り替え：`CasinoFloorVisibility`（GameRoom の「Roomies_Casino/FloorVisibility」）。2 階・3 階の中身は、その階にいる人の画面でだけ出す。エディタでは全部出たまま
- 配置ツール：`Roomies/Casino/1 Build Building`（＝`Roomies/Art/Rebuild/3 Casino`）、`Roomies/Casino/3 Place In Open Scene`
- `Rebuild/3 Casino` は建物だけを作り直し、まとめ直すのもカジノの 3 グループだけにした（`CombineGroups`）。
  前は町ぜんぶと遠景をまとめ直していて、実行のたびに約 100MB のメッシュとシーンが書き換わっていた。
  スロットの筐体・ブラックジャック台・スロットの並べ直しは `Rebuild/3c Casino Tables And Slots` に分けた
- `Restyle/Capture Shots`：`out|フォルダ` の行で書き出し先を変えられるようにした
- 確認（Play Mode・ホスト 1 人）：歩行確認 28 OK・1 NG（配達ゾーン。作業前と同じ）、仕組みの確認（スロット 3 台・ブラックジャック 3 回・通用口・牢屋）は作業前と同じ結果。
  重さ（カジノ前）：描画 5.01ms → 5.40ms、三角形 1,279,204 → 1,287,546、描画回数 1,961 → 1,802（1 回ずつの計測。ばらつきの範囲）
- EditMode：Roomies のテストは前と同じ 13 件の失敗、新しい失敗なし
- 写真：`D:\TK230088\Leica\brain\tmp_roomies_casino_build_20261123\stage2\`
- 未確認：上の階へはまだ行けない（段階 3 のエレベーターで確かめる）。階ごとの表示の切り替えも段階 3 で確かめる
- メモ：1 回目の実行で町ぜんぶのメッシュが書き換わったので、控え（`refs/backup/casino-20261123-164826`）を取ってから自分の実行で変わったファイルだけを戻し、道具を直して実行し直した。
  Play Mode の確認はホストのセーブ（LocalLow の roomies_save.json）を上書きする。最初の 1 回は控えを取らずに実行してしまった（中身は確認用の Day1 のセーブになった）。以後は Play の前後で控えて戻している

## 2026/11/23｜カジノ 段階1：得しすぎの台を直す

ゆせさんの返事（11/23 16:24「全部やっていいよ」）。設計案は `D:\TK230088\Leica\brain\tmp_roomies_casino_plan_20261123\index.html`。Roomies_save で直接作業（ブランチ art/open-views-20261119）。

- スロット（`Slot.prefab`）：当たりの重みをコードの元の値に戻した（スター 50→30、宝石 10→5、7 が 5→2）。戻る割合の期待値は 116.6% → 96.2%
- スロットのフィーバー：無料の回は「フィーバーが始まった回の賭け金」で配当を決める（`SlotMachine.feverBetCost`、サーバーだけが持つ）。
  10R で 7 を当てて 100R に切り替える抜け道（最大 231%）をふさいだ
- `SlotMachine.ExpectedReturn()`：重み・配当・フィーバーから戻る割合を計算する（インスペクターの右クリック「Log Expected Return」でも出る）
- 家具のアーケード：景品の上限 ¥250 → ¥120、外れる確率 0.45 を `arcadeMissChance` としてインスペクターに出した。戻る割合 160% → 約 89%
- テスト `RoomiesCasinoTests`（2 件）：スロットとアーケードの戻る割合を、プレハブの値から計算して確かめる
- 確認：コンパイルエラー 0。EditMode は Roomies のテスト 13 件が前と同じ失敗（ネットワーク・家賃・採掘）、新しい 2 件は成功
- 未確認：Play Mode でのフィーバー中の賭け金の切り替え（段階4のあとの通し確認でまとめて見る）

## 2026/11/23｜部屋の小物と大きい面に描いたテクスチャを貼る

ゆせさんの返事（11/23 07:17「よい。テクスチャも貼り込んで」）。worktree `art/props-pass1` で作業。Codex が作ったテクスチャ（`D:\TK230088\Leica\brain\tmp_roomies_textures\`）の元の PNG を使った（_2x2 とプレビューは使っていない）。

### 小物（アトラス props_atlas.png を 1024 → 2048 に）
- 缶のラベル 6 種（架空の名前）：缶の種類を 8 → 6 にし、胴の色をラベルに合わせた。ラベルの帯を 2.75:1 に（高さ 0.018〜0.096m）
- 瓶のラベル 3 種：ラベルの帯を 5.5:1 に（0.055〜0.095m）。瓶 4 種のうち 4 種目は 1 種目のラベルで緑のガラス
- ピザの上面：チーズの地に、チーズ・ペパロニ・ピーマンの絵を重ねて組む（ペパロニは形の円盤と同じ位置）
- 雑誌の表紙 4 種：表紙の箱・写真の箱・題名の文字をやめ、表紙の絵の板 1 枚に（雑誌の部品 38 → 24）
- 冷蔵庫の扉のメモ（`Restyle Night Prefabs`）と机の付せん 2 枚：メモの絵の板（アルファで切り抜き）。扉の「当番表」の文字・線・写真・クーポンの箱はやめた
- 紙くず 4 種：絵の板（アルファ、周りの点々は消す）。乱数の順は前と同じで、散らかりの位置は変わっていない
- ネコのネオン：管 13 本をやめ、`cat_neon_pink` の線を切り抜き、`cat_neon_mask` の白線を光らせる板 1 枚に（マテリアル `props_neon_cat`）
- 観葉植物の葉：葉の絵（ポトス）を角の立ったメッシュの葉に貼った（採用）。板＋アルファの案（ポトスとマドカズラを交互）も撮って比べた。
  板は輪郭が本物らしいが、切り抜きのマテリアルが増え、横から薄い板が見えるので不採用（`PlantCardLeaves` で切り替えられる）
- 元の絵はプロジェクト直下の `ArtSource/Props/`（取り込まない）。Build Room が切り出し・回転・にじみ止めをしてアトラスに組む

### 大きい面（Textures/Tiles、1024、色とノーマル）
- 床（板の幅 約 0.13m）・壁は元の素材（Restyle の floor_planks・wall_plaster。家のプレハブの部品なのでテンプレの子に替わらない）に `2 Surface Detail` で貼る
- ソファ（織り目 約 7mm）・段ボール・ラグ（模様 約 0.2m）はテンプレの子に貼る。前の床の finish_floor の上書きは消した
- ノーマルは OpenGL 形式なので反転なし（Normal map として取り込み）。色は「元の色 ÷ 絵の平均の色」で部屋の配色にそろえた

### 容量と確認
- 圧縮後の大きさ（部屋で使うテクスチャの合計）：117.8MB → 134.0MB（+16.2MB）。小物アトラス 2048 BC7 5.3MB、タイル 10 枚 各 1.3MB（BC7）、ネオン 2 枚 各 0.7MB。
  使わなくなったのは finish_floor（1024）・finish_cardboard（512）。リポジトリは元の絵とタイルで約 18MB 増えた
- GameRoom の部屋：描画物 629 → 607、三角形 149,833 → 147,115。小物以外の部品の一覧は差 0（部屋の外は冷蔵庫の扉の子が 7 つ減っただけ）
- EditMode：245 件中 231 成功・13 失敗・1 スキップ（作業前と同じ失敗）
- ジミックのプレハブにテンプレとベベルをかけ直したとき、Slot・BlackjackTable・Bed も書き換わったが、今回の対象ではないので元に戻した。finish_* と BobBody.mat の自動の書き換えも戻した
- 比べるページ：`D:\TK230088\Leica\brain\tmp_roomies_textured_20261123\`（前・形・テクスチャの 3 段）
- 未確認：Play Mode・夜の明かり・実機での負荷

## 2026/11/23｜部屋の小物をローポリのメッシュに（缶・瓶・観葉植物・電球・ピザ）

ゆせさんの依頼（11/23 06:36）。控えのブランチ `backup/open-views-20261123` から worktree（`D:\Bonchan\Roomies_wt\props-pass1`、ブランチ `art/props-pass1`）を作って作業した。
`D:\Bonchan\Roomies_save` には触っていない。push はしていない。外部の素材は使っていない（形もテクスチャもコードで作った自作。クレジットに書く物はない）。

### 作り直した物（`RoomiesRoomRestyleBuilder.Props.cs`）
- 缶：箱・円柱 3 つ → 八角の 1 つの形（色 8 種、ラベルの帯・プルタブ付き）。ラベルはアトラスの帯（4:1）を周り 1 周に貼る UV
- 瓶：3 つ → 1 つ（ガラス 4 種＝茶・緑・茶・透明っぽい色、ラベル 4 種）。どの瓶がどの種類かは置く位置で決まる（乱数は使わない）
- ピザと箱：箱・ふた・耳・チーズ・ペパロニ 7・ピーマン 6 の 17〜21 個 → 箱とピザで 1 つ。ピザは 8 切れ（テーブルの物は 1 切れ食べたあと）、
  上面はアトラスの円（真上から貼る UV）。ペパロニは薄い円盤の形でも載せる（`PizzaToppingDiscs`）。ふたは架空の柄
- 観葉植物：鉢・土・茎 11・つぶした球の葉 11 の 24 個 → 1 つ。葉は中央で折れたハート形で、茎 1 本に 3 枚。茎の向きと長さの式は前と同じ。
  葉を板＋アルファにする形も作れる（`PlantCardLeaves`。マテリアル `props_atlas_cutout`）。比べて、角の立ったメッシュの葉を既定にした
- 電球：球 → ソケット付きの六角の電球（光る玉とソケットの 2 面）。電飾はソケットの上がコードに付き、少しずつ左右に傾く。吊りランプ 2 つの電球も同じ形
- 色はすべてアトラス `Assets/_Art/Restyle/Props/props_atlas.png`（1024。ラベル・ピザの上面・ふたの柄・葉の板・単色の色見本）と
  マテリアル `Assets/_Materials/Props/props_atlas.mat`（URP Lit、つや 0.12、GPU インスタンシング ON）を使い回す。テンプレや Bevel の対象外の場所に置いた
- 本物のテクスチャ：`Assets/_Art/Restyle/Props/Source/` に `can_label_0〜7`・`bottle_label_0〜3`・`pizza_top`・`pizza_box_print`・`leaf_card` の PNG を置いて
  Build Room を実行し直すと、その区画に貼られる（README.txt）

### 作り直しと確認
- GameRoom と MainMenuSteam で Build Room / Build Title Room を実行した（`RoomiesPropsCheck.BatchRebuild`）
- 小物以外の部品（位置・向き・大きさ・メッシュ・マテリアル・明かり・当たり判定）の一覧は、作り直しの前後で 2 つのシーンとも差 0 だった（手で直した物は消えていない）
- 数（GameRoom の Roomies_RoomRestyle）：描画物 761 → 629、三角形 185,582 → 149,833、プリミティブの部品 731 → 533。
  小物だけでは部品 205 → 73、三角形 45,376 → 9,627、マテリアル 25 → 8（電球は光る素材＋アトラス）。タイトルも同じ減り方（854 → 722）
- 同じ角度の写真 4 組と比べるページ：`D:\TK230088\Leica\brain\tmp_roomies_props_20261123\`（`RoomiesPropsCheck.BatchShots`。編集画面の明かりで撮った）
- EditMode テスト：前 245 件中 231 成功・13 失敗・1 スキップ、後も同じ（新しい失敗なし。13 件は前からのネットワーク・家賃・採掘の失敗）
- 作り直しのあとに自動でかかる仕上げ（Material Finish）が `finish_cardboard/plaster/weave.png` と `BobBody.mat` をわずかに書き換えた（画素の差は最大 7/255）ので、元に戻した
- 未確認：Play Mode・夜の明かりでの見た目・実機の描画負荷。部屋の別の観葉植物（家の中の `planter`。`Resources/RoomiesArt` のライブラリの物）は
  ライブラリを作り直す道具の担当なので今回は替えていない。`RestyleMeshes.asset` には前の缶・瓶の形（使われていない）と葉を板にした植物の形が残っている

## 2026/11/14｜町の改善：ローポリ上位5つ・境界の外の囲いと霧・大通りの歩道橋

ゆせさんが調査ページ（ローポリと空間）から選んだ3つ（11/14 10:40）。ブランチ `art/town-20261114`（feat/redesign-stage1 の上）。push はしていない。
作業はサブエージェントに項目ごとに分けて頼み、結果の画像と記録を見て確かめた。外部の素材は使っていない（コードで組んだ自作）。

### 1. ローポリ上位5つ（見た目だけ）
- 配達トラック（`32e805d`）：`Pivot_Drive/Visual/Placeholder` を `Visual/Truck` に作り直した（角丸の運転席・引っ込んだ窓と枠・格子・ライト・バンパー・
  ミラー・ホイール付きのタイヤと泥よけ・荷台の縦板・横のロゴ）。ぶつかるだけの当たり判定は `Visual/Truck/Collision` に前と同じ形で残し、
  荷台の判定・NetworkObject・乗る位置・看板は触っていない（`RoomiesDeliveryTruckBuilder.Look.cs`）
- 高架と電車（`ea035f7`）：桁下に鋼の桁3本と補強、明るい下面、丸い橋脚と頭の台・支え・排水管、防音壁、架線の柱。電車は角丸の車体・窓・台車
- 観覧車（`d0b6131`）：外輪と内輪・はしごの補強・ハブ・A形の脚・丸いゴンドラ・電球の列（回るスクリプトは付けていない）
- 遠景のビル・倉庫・工場（`8736a30`）：付け柱・パラペット・階段室、波板とシャッター、のこぎり屋根と煙突。乱数の順は前のまま
- 牢屋の作業台（`851444d`）：プレハブ `JailLabor_Placeholder` の `Visual/Workbench`（天板・棚・万力・工具・有孔ボード・電気スタンド）。
  シーンにだけあった前の見た目「Workstation Art」は二重になるので消した。当たり判定と `SmugglingJailLabor` は触っていない

### 2. 境界の外の囲いと霧
- 囲い（`219d4e8`、`4 Enclosure`）：北は家並みの裏（窓・室外機・雨どい・物干し）とブロック塀・生け垣、西は倉庫の裏と工事中の囲い（大通りをふさぐ）、
  東は線路の土手と擁壁・金網（大通りはトンネルの入口で止める）、南は板塀ですき間を埋めた。当たり判定なし、遊べる範囲と `Roomies_Boundary` は変えていない
- 霧（`8345974`、`7 Distance Fog`）：線形 80→700m。頼まれた 60→350m では山が白い平らな形になったので広げた。色は朝 (0.62, 0.74, 0.88)・夜 (0.04, 0.05, 0.12)。
  `RoomTimeOfDayLighting` に `applyFogColor`・`morningFogColor`・`nightFogColor` を足し、明かりと同じ朝夜の混ぜ具合で `RenderSettings.fogColor` を変える
- 霧を入れて12台まとめて撮っているときに、Unity が GPU のエラー（Unrecoverable GPU device error）で落ちた。再起動の「Recovering Scene Backups」は Yes にした
  （`Assets/_Recovery/` は未追跡のまま、コミットしていない）。そのあとは2〜3台ずつ間をあけて撮り、落ちていない

### 3. 大通りの歩道橋（`0ee24db`、`5 Footbridge`。確認ツール `59dd0c8`）
- 中心 x -19.6、z -8.4〜8.4 をまたぐ。床の高さ 4.6m（車道から約3.95m）、通路の幅 約2.1m
- 南の階段は EXPRESS の前を西へ下りる（箱の出る所のそば）。北は階段（北の芝生へ）とスロープ（歩道沿いに東へ、トラックの方の x -5.7 まで、20°）
- 階段は1段 0.23m × 20段・踏み面 0.30m（当たり判定は段の先をつないだ坂の板）。手すり 1.1m、縦の柵は 0.9m ごと（すき間 約0.82m）。
  手すりの上 1.1〜3.2m に見えない当たり判定の板（柵の間に挟まって跳んで落ちるのを防ぐ）
- 地面の当たり判定（pPlane1）は割っていない。橋は町のプレハブ「Town footbridge」の中

### 確認したこと
- コンパイル エラー0。Play Mode（ホスト）：
  - 配達の通し確認 38件 OK（歩道橋のあと）。トラックを作り直したあとも ng 0
  - Gimmick Check：牢屋の作業台に視線が届く・格子の外へ出られない
  - Walk Check：28 OK・1 NG（NG は前からある「delivery zone」がトラックの当たり判定で止まるもの）。歩道橋の道すじ3本を足して OK
  - Footbridge Check：22 OK。両方の階段とスロープを上り下りできる。橋・階段・スロープの端から横へ出ようとすると、歩いても跳んでもしゃがんでも止まる
  - 箱を持って南の階段→橋→スロープ→荷台へ運べた（途中で手から離れない、¥100 のまま）。持った箱を手すりの外へ落とすと道に落ちて ¥100→¥48。
    小さいレア箱は柵の間を滑って落ちて割れた
  - 夜になると霧の色が夜の色に変わる（`Temp/RoomiesTown/fog.txt`）
- 重さ（Perf - Measure In Game、描画時間の中央値）：spawn 7.20→7.05ms、street 5.89→5.30ms、casino 5.85→5.53ms（増えていない）。
  三角形は spawn 129万→151万、描画の呼び出しは spawn 2811→3744・casino 1429→2234 と増えた。記録は `Docs/town_20261114/perf_before.txt`・`perf_after.txt`
- 前と後：`Docs/town_20261114/before_*.jpg`・`after_*.jpg`（同じカメラ。カメラの一覧は `views.txt`）

### まだ確認していないこと・残っている問題
- クライアント（2人目）では見ていない。夜から朝へ戻るときの霧の色は見ていない
- **ふつうの箱（1m角）は手すりの柵の間を通らない**。1m の箱が通るすき間は、しゃがんだプレイヤー（直径1m）も通れてしまうため両立できない。
  持った箱は手すりの外に出る位置にあるので、外へ落とす・投げることはできる
- 夜の東の端（土手・バリケード）はかなり暗い（夜の補助の光が届かない）。土手は z ±70 で途切れる（空から見たときだけ）
- 描画の呼び出しがカジノ前で約1.5倍に増えた（描画時間は増えていないが、遅い PC では確かめていない）。囲いと歩道橋は区画に分けずにまとめていて、
  `9 Combine For Speed` をあとで実行すると24mの区画に分け直される
- `Build Distant Backdrop` を実行するたびに `M_Ground_Outer.mat`・`glow_bulb.mat` が関係なく書き換わる（毎回元に戻した）。
  囲いを作ると窓の素材3つ（`town_home_window_dark/lit`・`town_jail_frosted`）の古い行が消える（コミットしていない）
- Unity が落ちた原因（GPU が止まった）は分かっていない
- 前からの未コミットの変更（Player.prefab・Emissive/Town など）は触っていない


## 2026/11/14｜第1段階の残り（あおり・走り去り・シーン配置の箱）と、ドキュメントの食い違いを直した

ゆせさんが選んだ A・B（11/14 10:30）を Leica さんから受けた。ブランチ `feat/redesign-stage1`。第2段階には入っていない。

### A. 第1段階の残り
1. **荷台のあおり**（`8cbcd27`）：後ろに床から 0.3m のあおり（当たり判定付き）。荷台の床と板に物理の素材 `TruckBedSurface`（跳ね返り 0・摩擦ふつう）。
   最初に 0.4m で試したら、持った高さから投げた箱（ふつうの箱は約1m角）があおりの縁に当たって戻った。摩擦を強くした回は、あおりの上に乗った箱が
   止まって口をふさいだ。0.3m・摩擦ふつうにした
2. **走り去る**（`63a2c41`）：プレハブに軸 `Pivot_Drive`（見た目 `Visual` と看板 `Anchor_Sign` はこの下。荷台の判定と `Anchor_Board` はルートのまま）。
   発車でサーバーが `away`（NetworkVariable）を立て、各自の画面で、左へ半径3mで曲がって西へ20m加速し、5秒で消える。朝になったら元に戻り、
   荷台の場所にある箱を数え直す。出かけている間は積めない。お金の確定は前と同じく発車の瞬間（走り去る前）。
   トラックの北 2.4m に町の境界の壁があるので、まっすぐではなく左へ曲がる（西は境界まで約33m、当たり判定なし）。半径・距離・秒数はインスペクター
3. **シーン配置の箱**（`ae02af1`）：箱を消すのを `DeliveryItem.ServerRemove` にまとめた。シーンに直接置いた箱（SM_Box_Wood_L・mod_box01_low）は
   `Despawn(false)` で外して隠す（`OnNetworkDespawn` で `SetActive(false)`）。集荷場が出した箱は今までどおり破棄。
   **シーンから消して補充に任せる案はとらなかった**：町の決まった場所（留置所の前と道路）に箱がある見た目と遊びが変わるため。
   NGO の中（`SceneEventData`）を読み、遅れて入った人にも「外れた箱」の一覧が届き、その人の画面でも `OnNetworkDespawn` が呼ばれて隠れることを確かめた（コードを読んだだけ）
4. 通し確認 `Roomies/Delivery/Play Test` に、強く投げ込む（荷台が空のうちに 6・8・10m/s）・走り去る・朝に戻る・NGO の警告の確認を足した（`5383e60`）

### B. ドキュメントとコードの食い違い
1. `ROOMIES_NIGHTLY_REVIEW_2026-07-30.md` の N キー：「製品版で日付スキップ用デバッグキーが動かないよう制限」は、第1段階の `#if UNITY_EDITOR || DEVELOPMENT_BUILD` で今の状態と合っている。直していない
2. `Night/SLEEP_AND_REQUESTS.md`：「HUDに出ない」を、いまの表示（`HudThemer.DefaultObjective` が `StatusText` を出す）に直した（`f65c79a`）。
   **この PROGRESS.md の 2026/10/23「寝る仕組みと今日のおねがい」の「おねがいの進み具合がHUDに出ない」も今は違う**（HUD の実体化 `81c8cbc` 以降は
   「いまの目標」に出る）。PROGRESS.md の決まり（過去の記録を書き換えない）に従い、元の記録は残してここに書いた
3. 家具のカタログ：「移動速度アップは部屋にいる間だけ」という文は、カタログ（`NIGHT_FURNITURE_CATALOG.md`）に**無かった**（前回の報告は、
   サブエージェントの読みをそのまま伝えた誤り）。コードは、家具が Room タグの床にあれば全員に、家の外でも効く（`PlayerMovement.cs` 393行あたりで
   `FurnitureEffectManager.MoveSpeedMultiplier` を掛けるだけで、プレイヤーの位置は見ていない）。カタログの頭に「いまの実装」の表を足し、
   効く範囲を書いた。`FURNITURE_NETWORK_SETUP.md` の「各自の足元の家具」も直した（`cc3aabe`）
4. カタログの素案の表で、コードに無い効果に「（未実装）」、店に無い家具に「（未実装・店に無い）」を付けた（`3977267`）
5. `ROOMIES_REVIEW_2026-09-05.md` の「破損罰金」を、値段が下がって0で割れる・トラックの発車で報酬確定、に直した（調査当時の仕組みも括弧で残した）（`5e9dbb0`）

### 確認したこと
- Unity のコンパイル：エラー0
- Play Mode・ホスト1人で `Play Test`：38件 OK（最後の回）。強く投げ込んだ3つとも荷台に残る、発車で走り去る途中・消える・荷台は空、
  シーンに直接置いた箱を運び出しても NGO の警告0件で隠れる、寝て朝になるとトラックが元の場所に戻る、ほか前回の確認（値段・荷台・発車・
  置いていかれる・運び屋・家具・寝る・逮捕と牢屋）も通った。通しで NGO の警告0件

### まだ確認していないこと・残っている問題
- クライアント（2人目）では確かめていない（理由は前回と同じ：Steam の通信で同じ PC の2つ目がつなげない）。走り去る動きの見え方、
  シーン配置の箱が遅れて入った人の画面で隠れること（コードを読んだだけ）は未確認
- 走り去る道（西）は当たり判定の無い木や家の見た目と重なるかもしれない（見た目は目で見ていない）。タイヤは回らない
- 走り去るとき、見た目の当たり判定（`Visual` の中）も動く。近くに立っている人をすり抜ける形になる（押しはしない）
- ふつうの箱は約1m角と大きく、持った高さから真後ろへ投げるとあおりや床の縁に当たりやすいかもしれない。手で遊んでは確かめていない
- 前回からの未コミットの変更（Player.prefab・BobBody.mat など）は触っていない


## 2026/11/13｜再設計 第1段階：お金の不具合5件・割れ物の値段・トラックで持ち帰って報酬確定

ゆせさんが再設計の方向を承認（22:08）。Leica さんの指示で第1段階だけ実装した。ブランチ `feat/redesign-stage1`（art/restyle-20261113 から）。push はしていない。
第2段階以降（運び屋の袋を投げられる物に・救出・2人で運ぶ荷物など）は承認待ちで、手を付けていない。

### 今回の変更
1. **お金の不具合5件**（`219e37c`）
   - ちょきんばこ：自分の稼ぎを見せるだけにした。個人の稼ぎ（PlayerEarning）は記録で、お金は稼いだ時点で共同口座に入っているため、
     前は同じお金がもう一度入っていた
   - 自販機・コーヒーの代金は新しい理由 `FurnitureUse`（「家具を置く」のおねがいに数えない）
   - 冷蔵庫の故障のあと、夜のうちに直していれば次の食費を2倍にしない
   - 食費は共同口座から「ひとりあたり × 人数」を払い、個人の稼ぎにも記録する（新しい理由 `FoodBill`）。貯金で逃れられなくなった
   - 落とし物も共同口座に入れる（ちょきんばこでお金を移せなくなったため。前は個人の記録にしか入らなかった）
   - N キーのターン送りは Editor と Development Build だけ（`#if`）。シーンの `enableDebugDaySkip` は ON のまま
2. **割れ物の値段**（`162ab19`）
   - `DeliveryItem`：値段（NetworkVariable、サーバーだけが書く）。しきい値（3m/s）を超える衝撃で「最初の値段 × 0.1 × 壊れやすさ × 超えた速さ」を減らす。
     0 で割れて消え、集荷場に補充。減ったら `money/spend`、割れたら `mining/break` の音。何かに触れたら即割れ・罰金¥300はやめた
   - 一度も持たれていない箱は減らさない（集荷場の SpawnPoint が地面から約5.75mの高さにあり、出た箱が落ちてくるため）
   - 値札は箱のプレハブの `Anchor_PriceTag/PriceTag`（TMP）。カメラの方を向き、18m より遠いと消える
   - シーンに直接置いてある箱2つ（SM_Box_Wood_L・mod_box01_low）にも値段が付くようにした（`rareByDefault`。rare_Box はオン）
   - `GameBalance`：ふつう¥100・レア¥300、しきい値、減り方、壊れやすさ（ふつう0.6・レア1.5）、待ち時間0.3秒
   - `CarryableObject`：最後に持った人（`ServerLastHolderClientId`、サーバーだけ）を覚える
3. **トラックで持ち帰って報酬確定**（`c3dc97c`）
   - `DeliveryTruck`（`Assets/_Prefabs/Delivery/DeliveryTruck.prefab`。ルートに NetworkObject・荷台の判定、`Visual/Placeholder` に仮の見た目、
     `Anchor_Board`・`Anchor_Sign`）。GameRoom の配達ゾーンの所（-3.8, 0, 19.3）に、荷台の口を南へ向けて置いた
   - 朝→夜に変わった瞬間に発車。荷台にあって誰も持っていない箱の、いまの値段を1箱ずつ `DeliveryReward` で共同口座へ（おねがいの「配達○件」も数える）
   - `Anchor_Board` から 6m 以内の人は「乗った」→家のスポーン地点へ（朝と同じ `ServerRespawn`）。それ以外は置いていかれて町に残り、
     その人が積んだ箱の稼ぎは個人の記録に入らない（お金は口座に入る）。牢屋の人は数えない
   - 残り 60・30・10 秒で全員に知らせる（実際の残り秒数を出す）。看板に発車までの時間と荷台の個数・合計
   - 町の箱は 4個（荷台の中は数えない）まで補充、全体で 16個まで
   - 古い納品ボタン（DeliveryButton）はシーンで非表示にした（コードは残してある）
   - HUD の朝の目標を「荷物をトラックに積もう（朝の終わりに発車）」に
   - 値段・締め切りの知らせ・乗る距離・箱の数は `GameBalance`（`Roomies/Balance/Rebuild Game Balance` で新しい項目を書き出すようにした）
   - 配置ツール：`Roomies/Delivery/1 Build Price Tags`・`2 Build Truck Prefab`・`3 Place Truck In Open Scene`（`RoomiesDeliveryTruckBuilder`）
   - 通し確認：`Roomies/Delivery/Play Test (Play Mode)`（`RoomiesDeliveryPlayTest`。結果は `Temp/RoomiesDelivery/playtest.txt`）

### 持ち主の付け替えには触れていない（理由と、いまの4点）
値段と荷台の判定をサーバーだけで決めるために、荷物はこれまでどおりサーバーが動かす（持ち主の付け替えはしていない）。いまの作りでは：
- 同期の遅れ：ゲストが持った箱は、手元の位置を毎フレームサーバーへ送り、サーバーの動きが戻ってくるので、通信の往復ぶん遅れて見える。投げる力もサーバーが加える（変えていない）
- 不正な確定：荷台に入ったかはサーバーの当たり判定だけ、値段はサーバーだけが書ける。クライアントが送れるのは「持っている位置」で、
  サーバーが本人から 4.5m 以内に縮める（荷台に置くのは本人が近くにいれば正当な操作）
- 取り合い：サーバーが届いた順に処理し、先の人が持つ。後の人は約0.75秒でローカルの状態を戻す（PlayerInteract）
- 持っている人の切断：サーバーが0.5秒ごとに確かめ、持ち主がいなければその場で離して重力を戻す（サーバーの物のまま）

### 確認したこと
- Unity のコンパイル：エラー0（各段階）
- Play Mode・ホスト1人で `Play Test` を通した：30件 OK（最後の回）。値段の初期値、誰も持っていない箱は落としても減らない、
  0.6m からそっと置くと減らない、4m から落とすと減る（¥99→¥51 など）、0 で割れて補充、荷台の上で持っているうちは数えない、
  荷台に落とす・投げ込むと数える、発車で口座に入る（荷台の値段と入金が一致）、積んだ人の稼ぎ、手に持った箱は残る、乗った人は家へ、
  置いていかれた人は町に残り稼ぎに入らない、運び屋の成功、家具を買う、寝て朝になる、逮捕→牢屋→作業10回で釈放
- 既存の `Gimmick Check`：スロット3台が回る・ブラックジャック3回が配られて戻る・カジノの通用口・牢屋の格子と作業台、すべて期待どおり
- コンソールにエラー・例外なし

### まだ確認していないこと・残っている問題
- **クライアント（2人目）では確かめていない**。通信が Steam（SteamNetworkingSocketsTransport）で、同じ PC の2つ目は Steam でつなげない。
  Multiplayer Play Mode はエディタ組み込みで、スクリプトから仮想プレイヤーを起動できなかった。クライアントから見た値札・看板・
  荷台への投げ込み・置いていかれる判定は未確認
- お金の不具合5件は Play Mode で個別には確かめていない（ちょきんばこ・自販機・冷蔵庫の修理と食費2倍・製品ビルドの N キー）。
  食費が共同口座から引かれることは通し確認の記録（`FoodBill`）で見た
- 手でキーボード操作して遊んではいない（テストはサーバーの処理を直接呼んでいる）。値段の減り方・知らせの頻度・トラックの位置の遊び心地は未確認
- 荷台の中で、持った箱を動かしたり箱を投げ込んだりすると、積んである箱が押し出されたり値段が下がったりする（物理どおり。笑いになる面もあるが、強すぎるかは遊んで見る）
- 荷台の後ろは開いていて、側板は 0.7m。勢いよく投げ込むと跳ねて外へ出ることがある
- シーンに直接置いてある箱2つを割る・発車で消すと、NGO が「シーンの物を消すのは勧めない」と警告を出す（前の納品ボタンも同じ消し方）。
  遅れて入ったクライアントでの見え方は未確認
- トラックは発車しても動かない（荷台が空になるだけ）。走り去る演出はない
- 値札の文字に縁取りがなく、明るい所で読みにくいかもしれない（見た目は未確認）
- 2人以上で同じ箱を交互に持った場合、稼ぎの記録は「最後に持った人」だけに入る

### 第2段階の前に決めてほしいこと
- 置いていかれた人への罰（いまは稼ぎの記録に入らないだけ）。タクシー代を引く・朝まで町にいる、などを足すか
- 値段の減り方（しきい値 3m/s・レアの壊れやすさ 1.5）でよいか。遊んでから GameBalance で直す
- トラックの位置（いまは留置所の西）と、集荷場（EXPRESS の荷さばき場）からの距離
- シーンに直接置いてある箱2つを残すか消すか


## 2026/11/13｜カジノの入口から中・外が見えない不具合を直し、スロットを右の壁ぎわに並べ直した

ゆせさんの返事（21:22）を Leica さんから受けた。push はしていない。ほかの建物は触っていない（下のまとめたメッシュを除く）。
- 原因：室内の壁の仕上げ（木の腰壁と布張りの板）を、正面の壁では端から端まで1枚で貼っていて、入口と通用口の開口をふさいでいた。
  当たり判定は付けていなかったので歩いて通れたが、外からは板の裏、中からは板の表が見えて、中・外が見えなかった
- 直したこと：正面の仕上げを開口のない区間と開口の上だけに貼る。入口と通用口の内側に金の額縁。スロット3台（シーンの Slot.prefab の
  インスタンス）を右の壁ぎわに部屋の中向きで並べ直した（位置と向きだけ。配置ツールの PlaceSlots）。敷物・スツール・両端の柱・吊り看板・
  明かりも合わせた。確認ツールの立ち位置を画面の向きから計算するようにした
- まとめたメッシュ（Town/Combined）は配置ツールが毎回作り直すので、ほかの建物の分も同じ形のまま ID だけ変わって保存された
- 比較：`rebuild3/x4_entrance_before`・`x4_entrance`（入口の外から中・中から外・室内・スロットの列。朝・夜）

確認：Play Mode（ホストで GameRoom）でスロット3台とも視線で選ばれて回り、口座が増減（WIN +30・WIN +10・MISS）。ブラックジャック3ラウンドを
遊び切り。通用口が開いて中へ入れる。道すじ26本（入口から中・中から通りへ出る・スロットの列まで を含む）とスポーン6か所は想定どおり。
未確認：2人以上のネットワーク、ビルド。

## 2026/11/13｜作り直し3：カジノ・留置所・メインの家を建物として0から作った

ゆせさんの依頼（20:34）「家と牢屋とカジノを根本から作り変えてほしい」を Leica さんから受けた。push はしていない。鉱山は触っていない。
外部素材は使っていない（`rebuild/SOURCES.md`）。比較は `Docs/restyle_20261113/rebuild3/`（x0_before → x1_casino → x2_jail → x3_house。
外観と室内を同じカメラで朝・夜）。

1. **カジノ**（ba65f04）：屋根付きの吹き抜けをやめ、壁・屋根・入口のある高さ 5.4m の建物にした。外観は電球のひさし（AFTER HOURS）・
   屋上の CASINO 看板・光る絵・金の柱。入口は開け放した大きな扉と、シーンの DoorPivot（通信の扉）を使う通用口。
   室内は格天井と間接照明・シャンデリア3つ・バー・両替所・ソファ・スロットの列の演出・ブラックジャック台のまわりの敷物とロープ。
   スロット・台・自販機・扉は動かしていない。古い屋根付きの当たり判定とベンチを外し、壁・屋根・バー・両替所・ソファに当たり判定
2. **留置所**（bb1cc2e）：レンガとクリームの石の警察の詰め所。受付の待合室（市松の床・カウンター・ベンチ・手配書）・面会の廊下・留置室。
   留置室を閉じ込める当たり判定・JailPoint・作業台は元のまま。入口をふさいでいた配達の箱（シーンの SM_Box_Wood_L）を入口の前の外へ動かした
3. **メインの家**（8361669）：1階はしっくいとよろい戸、2階は縦の板張りとしま模様の日よけ、寄棟の屋根。外階段を正面の壁に沿って
   西から上がる形にし、2階の出入口の前に木の踊り場（下は屋根のかかった玄関）。2階の部屋の中・スポーン・配達地点はそのまま

確認：コンパイルエラー0。シーン・プレハブの差分で、仕組みの物の当たり判定とスクリプトは変わっていない（変えたのは建物の壁・古い階段・
屋根付きの吹き抜けの当たり判定）。Play Mode（ホストで GameRoom）の `Gimmick Check`：スロット3台が回って口座が増減、ブラックジャックを
3ラウンド遊び切った、カジノの通用口が開いて（90°）中へ歩いて入れた、牢屋の移送・作業台に視線が届く・4方向とも出られない。
`Walk Check` の道すじ24本（家の階段から2階の扉・踊り場の下・カジノの入口からバーと両替所・留置所の入口から廊下・裏の取引の NPC まで、
を含む）とスポーン地点6か所は想定どおり。
重さ（`Perf - Measure In Game`、中央値）：出てくる位置 6.52ms・三角形 約129万、通り 5.19ms・約99万、カジノの前 5.28ms・約115万
（前の回は 6.26ms／5.01ms／4.85ms）。作り直した建物と道路を隠すと 0.3〜0.5ms 速くなる。
未確認：2人以上のネットワーク（ほかの人の画面での扉の開け閉め・カジノで遊ぶこと）、ビルド、プレイ中の朝⇔夜の切り替え。
カジノの左の壁で止まるかの確認は、手前のバーのカウンターで止まった（壁そのものでは試していない）。

## 2026/11/13｜スロットの筐体を Slot.prefab の中で0から作り直した

ゆせさんの返事（18:46）「スロットのプレハブも作り直していい（未コミット分は捨てていい）」。Leica さんから受けた。push はしていない。
- 捨てる前の Slot.prefab の差分（`reelLoopInterval: 2.5` の1行）を `Temp/slot_prefab_uncommitted_20261113.diff` に保存してから捨てた
  （Unity の Temp フォルダーは Unity を閉じると消えることがあるので、作業用の場所にも同じ物を残した）。ほかの未コミットの変更には触っていない
- `Rebuild/3b Slot Cabinet (Slot.prefab)`：古い見た目（RoomiesSlotArt）を消し、`Visual/Cabinet` に筐体を0から組んだ。視線で台を選ぶ当たり判定
  （Visual の BoxCollider）・画面の Canvas・SlotMachine と NetworkObject はそのまま。前にシーンの3台に足した筐体は消し、表示を切った上書きは戻した
- 比較：`Docs/restyle_20261113/rebuild2/b5_slot_before`・`b5_slot`

確認：コンパイルエラー0、シーンとプレハブの差分で当たり判定とスクリプトは変わっていない。Play Mode（ホストで GameRoom）の `Gimmick Check`：
スロット3台とも視線で選ばれ、距離判定を通り、回った（MISS・WIN +10・MISS。口座 1000→990→990→980）。
ブラックジャックを3ラウンド最後まで遊んだ：1・3ラウンド目はスタンドで勝ち（+10）、2ラウンド目はヒットのあと負け（−10）。どれも 2〜3.5 秒で待機に戻った。
牢屋の移送・道すじ18本も前と同じく想定どおり。
未確認：2人以上のネットワークで、ほかの人の画面でも新しい筐体が見えること（プレハブなので同じはず）。ビルド。

## 2026/11/13｜作り直し2：葉の揺れ・牢屋・メインの家・カジノ・道路

ゆせさんの依頼（17:19）を Leica さんから受けた。push はしていない。鉱山は触っていない。外部素材は使っていない（`rebuild/SOURCES.md`）。
比較は `Docs/restyle_20261113/rebuild2/`（b0_before → b1_jail → b2_house → b3_casino → b4_road。朝・夜を同じカメラ・1920×1080。
揺れは w1_wind に2時刻と差分の画像）。

1. **葉の揺れ**（6396208）：自作シェーダー `Roomies/Foliage Lit`（頂点だけを揺らす。影も同じだけ揺れる。カメラから遠いと止まる）。
   葉・針葉・草の束の素材をこのシェーダーに切り替え（`Nature/4 Wind On Leaves And Grass`）。木と草のメッシュは作り直していない
2. **牢屋**（0c9aa31）：`Rebuild/1 Jail`。閉じ込める当たり判定・JailPoint・作業台・看板の文字・明かりはそのまま、見た目だけ0から。
   ブロックの外壁、塗り分けた内壁、丸い鉄格子と錠の扉、2段ベッド・便器と洗面台・ベンチ・かご付きの灯・高窓、外の灯と監視カメラ
3. **メインの家**（17a2285）：`Rebuild/2 Main House`。2階の部屋・壁・床・階段と屋根の当たり判定・出入口はそのまま、外まわりを0から。
   1階のレンガの外壁（当たり判定つき）、2階の板張りと窓枠・植木箱、正面に妻を向けた切妻屋根、外階段と手すり、玄関の庇と灯り
4. **カジノ**（41184fe）：`Rebuild/3 Casino`。絨毯・壁・天井の照明・電球の看板・金の柱、左右の壁（右は通り抜けを残す）。
   スロットの筐体はシーンの3台で Visual の下に足した（Slot.prefab は変えていない。前後のハッシュが同じことを確認）。
   ブラックジャック台はプレハブの Visual の中で作り直し（部品の当たり判定は残す）
5. **道路**（97b0eac）：`Rebuild/4 Road`。アスファルト（骨材・細いひび・補修・タイヤの跡）、黄色の中央線・白線・横断歩道と停止線、
   1m の縁石と側溝、平板の歩道、下げた縁石と点字ブロック。元の線・歩道は当たり判定のない見た目だけだった
- 作業中、ゆせさんの未コミットの変更（Slot.prefab ほか）は残っていた（17:46 の「全部コミットしてる」のあとも git status に出ている）。
  なので Slot.prefab には触らない形のまま進めた

確認：コンパイルエラー0、シーン・プレハブの差分で当たり判定とスクリプトは変わっていない（足したのは牢屋の外壁3つ・家の1階の外壁・カジノの左右の壁）。
Play Mode（ホストで GameRoom）で `Town/Gimmick Check`：スロット3台とも視線の当たり判定で選ばれ、サーバーの距離判定を通り、1回ずつ回った
（WIN +15・MISS・WIN +10、口座が増減）。ブラックジャックも視線で選ばれ、手が配られ、賭け金が引かれた。牢屋は移送で JailPoint に移り、
作業台に視線が届き、4方向とも外へ出られなかった。`Walk Check` の道すじ18本（カジノの入口から台の前・右の通り抜け・左の壁を含む）と
スポーン地点6か所は想定どおり。
重さ（`Perf - Measure In Game`、ゲームの中で毎フレーム UnityStats の描画時間を 4 往復×60 フレーム、中央値）：
出てくる位置 6.26ms（作り直し2を隠すと 5.82ms）・三角形 約108万（隠すと約71万）、通り 5.01ms（4.92ms）・約78万、カジノの前 4.85ms（4.99ms）・約85万。
前の外から問い合わせる計測（約10〜11ms）は、ゲームの画面を測れていない回があったので使っていない。
未確認：ブラックジャックで最後まで遊び切ったか（スタンドの3秒後もまだ「ゲーム中」だった）。牢屋の朝の作業（E × 10）を実際に押すこと。
ビルド、2人以上のネットワーク、プレイ中の朝⇔夜の切り替え。

## 2026/11/13｜町の自然物の作り直し：木・山・草の地面

ゆせさんの依頼（14:38）「木や山、草の地面の見た目がローポリで微妙。もう少しハイポリで、リアルに」。Leica さんから受けた。push はしていない。
鉱山（入口を含む）は触っていない。外部素材は使っていない（すべて自作。`Docs/restyle_20261113/rebuild/SOURCES.md`）。
比較は `Docs/restyle_20261113/nature/`（n0_before → n1_trees → n2_mountains → n3_ground。朝・夜を同じカメラ・1920×1080）。

1. **木**（41a0fe5）：`Roomies/Art/Nature/1 Trees`。幹と枝の管＋アルファで切り抜いた葉の板（かたまりごとに3枚を十字に）。
   葉の法線を樹冠の外向きにしてふんわり見せる。針葉樹は段ごとの垂れた枝の板。近・中・遠の3段の LOD（遠いと消える）。
   種類5つ（庭木2色・街路樹・広葉樹・針葉樹）をプレハブに。町の庭8か所の球の木と、遠景の林・街路樹を置き換えた
2. **山**（3be202a）：尾根の出るノイズを重ねた高さの場のメッシュ（形3つ）。斜面と高さで草地・森・岩肌・雪を塗り分けたテクスチャと
   ノーマルマップ。雪の円錐をやめ、高い山は素材の中で雪に。遠い山ほど青み（町の色合いを残す）
3. **地面と草**：`3 Ground And Grass`。町の地面（pPlane1）は歩く面と当たり判定はそのまま、草・土・小石・小さな花を混ぜた町全体の
   テクスチャ（ノーマルマップ付き）＋近くの草の細かい模様。芝生の上だけに草の束（約1,400束・32区画。10m の区画ごとにまとめ、LOD で約35m より遠いと消える。
   影なし）。境界の外は起伏のある地面に（道・家・木の足元は平らに残す。当たり判定なし）
- 遠景の配置ツールは、作り直しのたびに素材の型をかけ直し、LOD の付いた物はまとめないようにした

確認：コンパイルエラー0、参照切れ0。シーンとプレハブの差分で当たり判定・スクリプトは変わっていない。各段階で朝・夜を撮影。
Play Mode（ホストで GameRoom）で歩行確認15本・スポーン地点6か所とも想定どおり（`Town/Walk Check`）。
重さ（Play Mode・GameRoom・自然物を出す／隠すを交互に、各30回の中央値）：通りの位置 5.86ms／5.35ms、出てくる位置 6.49ms／7.23ms（ぶれの範囲）。
三角形 約+15万（通りの位置 約47万→62万）、ドローコール 約+170。
未確認：前回の「約10.2〜10.6ms」とは計測の状態が違う（今回は位置で統計が変わり、ゲームの画面が測れている）ので、そのまま比べられない。
ビルドでの見え方と重さ、2人以上のネットワーク、葉の揺れ（入れていない。任意だったため）。草の束の密度とつやは目で見た調整のみ。

## 2026/11/13｜町の作り直し：窓と外壁・家と屋根・通りと夜の明かり・軽量化

ブランチ `art/restyle-20261113`。ゆせさんの返事（07:25）「町のモデルは昔の AI で作ったやつで微妙。思いっきり変えていい」。
Leica さんの依頼で前のセッション（6d56eec1）から引き継いだ。push・比較ページの公開はしていない。鉱山（`Roomies_Mining`）は触っていない。
外部の素材は使っていない（`Docs/restyle_20261113/rebuild/SOURCES.md`）。比較は `Docs/restyle_20261113/rebuild/`
（r0_before → r1_windows → r2_houses → r3_street → r4_light。朝・夜を同じカメラ・1920×1080。r7〜r9 の視点は段階2で足した）。

1. **窓と外壁**（a6d38e7、前のセッション。この記録はそのとき書かれていなかったので、ここに書く）：`Town/1 Windows And Walls`。
   CORNER STORE・NEIGHBORHOOD WORKS の正面をレンガ・しっくいの厚い外壁にして窓を埋め込んだ。ROOMIES EXPRESS の宙に浮いた窓を消し、
   シャッター・扉・事務所の窓を付けた。家の1階の窓も埋め込んだ。店2軒の本体に当たり判定を足した（ゆせさん OK）
2. **家と屋根**（d1bc74c）：`Town/2 Houses And Roofs`。裏の家並み11棟（境界の外。当たり判定なし）を、切妻屋根・軒・煙突・扉・
   埋め込んだ窓・前庭のある家に。遠景の家29棟も同じ形の簡単な版（四方に窓）。遠景の配置ツールも同じ形で作る。
   店3軒の屋上にパラペット・笠木・軒の出・室外機・水槽・点検口と手すり。参照切れの確認メニュー `Town/Check References`
3. **通りと夜の明かり**（b779b6e）：`Town/3 Street And Night Lights`。南側の街灯5本に光（北側と同じ）、店の看板の灯具とスポット、
   エクスプレスの軒下、裏の家並みの玄関灯。朝は消える（`6 Time Of Day Lighting` の表に `Shop light`・`Porch light` を追加）。
   夜のレンガの外壁が黒くつぶれなくなった。消火栓・マンホール・雨水ます・自転車ラック・郵便ポスト・新聞の箱・標識（当たり判定なし）。
   遠景のビルの窓の帯を、窓が並び一部に明かりの点く素材に
4. **軽量化**（29422b4）：`Town/9 Combine For Speed`。町の作り直しの部品と遠景を素材・区画ごとに1メッシュにまとめた
   （GameRoom の描画物 8,526 → 2,940、ドローコール 約2,710 → 約2,470）。小さな部品・ガラス・光る面と遠景は影なし。
   遠景の地面が町の地面の下にも敷いてあり二重に描いていたので、町の下を空けた（町を向いた視点で遠景の分が約2.1ms → 約0.7ms）
- Emissive の子マテリアルの `_Color`／`_MainTex` は Unity が保存のたびに書き足す行なので、戻さずにその状態でコミットした（Leica さんの指示）

確認：コンパイルエラー0、参照切れ0（素材なし・メッシュなし・外れたスクリプト）。各段階で朝・夜を撮影。配置ツールは2回目の実行で同じ結果。
シーン・プレハブの差分を「名前・位置・素材・当たり判定・スクリプト」で比べ、当たり判定とスクリプトは変わっていない（作り直した部品を除く）。
Play Mode（ホストで GameRoom に入る `Town/Walk - Enter GameRoom As Host`）で、プレイヤーの CharacterController を道すじ15本に沿って動かした
（`Town/Walk Check`）：歩道・車道・店の前・店のすき間・店の裏・荷さばき場・入口の階段・配達ゾーン・西と東の芝生は通れる。
CORNER STORE の扉の奥（本体）と南の境界では止まる（想定どおり）。スポーン地点6か所はどれも当たり判定と重ならない。
重さ：町を向いた5視点で、町の作り直しを出す・隠すを交互に描いた比較（エディタ、1080p、1回ごとに GPU を待つ）で、
部品は1視点あたり約0.8〜1.3ms、夜の明かりは約0.3〜1.1ms、遠景は約0.7ms（地面の二重描画をやめる前は約2.1ms）。ぶれは ±0.5ms 程度。
Play Mode のフレーム時間は約10.2〜10.6ms で、町の作り直しを隠しても差は ±0.35ms 以内だった。三角形 約139万。
未確認：段階1の前の「約9ms」と同じ条件では比べられていない。Play を押すと Boot → タイトル（MainMenuSteam）から始まるため、
これまでの「Play Mode・GameRoom」の計測はタイトルの画面だった可能性がある。またエディタの描画統計（profiler_get_rendering_stats）は
プレイヤーを動かしても三角形の数が変わらず、今のカメラに追従していない可能性があるので、ゲームの画面での町の重さは切り分けられていない。
ビルドでの見え方と重さ、ネットワーク（2人以上）、プレイ中に朝⇔夜が切り替わる場面は確かめていない。
Play 中の「The referenced script (Unknown) on this Behaviour is missing!」の警告は、今回の作業の前から出ている（Editor.log で確認）。

## 2026/11/13｜町に画質の改善を広げた（素材の型・ベベル・明かりと朝夜）

ブランチ `art/restyle-20261113`。ゆせさんの返事（06:52）「鉱山はまだ実装しない。町に実装して」。push・比較ページの公開はしていない。
対象は町のプレハブ `RoomiesNeighborhood`（通り・家の外側・店・庭・階段・留置所・配達カウンター）と GameRoom の遠景 `Roomies_Backdrop`。
鉱山（`Roomies_Mining` 以下。入口の小屋「ONE MORE ROCK」もここに入る）は、素材・ベベル・明かりのどれも対象外にした。キャラのメッシュも触っていない。
比較は `Docs/restyle_20261113/town/`（t0_before〜t3_light。朝・夜を同じカメラ・1920×1080 で撮影）。

1. **素材の型**（3cd255c）：`Material Templates/4 Apply To Town`。町の色の素材（RoomiesArt の blue・teal・cream など）を部品の名前で
   既存の型（コンクリート・アスファルト・屋根・木・葉・地面・ガラス・塗装金属・金属・壁・紙・布・ゴム）に振り分けた。型は増やしていない。
   子は `Variants/型/Town/元の名前.mat`（名前は元のまま＝足音の判定は変わらない）。町のプレハブ 650・シーン側 1,399 部品
2. **ベベル**（bb4592f）：`Bevel/Apply To Town`。町のプレハブ 310 部品。柱・梁・窓枠・階段・屋根は弱、看板・木箱・扉・カウンターは中、袋類は強。
   道・歩道・地面・ガラス・線・文字は丸めない。遠景は遠いので対象外。差分はメッシュの参照だけ
3. **明かりと朝・夜**：街灯 1→4（暖色・届く距離 10m）、夜の月明かり 0.12→0.25（DayManager のインスペクター値）、夜だけの月明かり色の
   補助の光3つ（店の正面が真っ暗にならないように）。朝は街灯と補助の光を消す（`RoomTimeOfDayLighting` に追加）
- 途中で、町の子マテリアルが部屋の子として扱われて色が濃くなる不具合があった。自分が入れた分だけ戻して直した
  （作業前に GameRoom・町のプレハブにゆせさんの未コミットの変更がないことを git status で確かめてから戻した）

確認：コンパイルエラー0。各配置ツールは2回目の実行で変更0。エディタの撮影で朝・夜とも参照切れ（ピンク）なし。
重さ（エディタ・Play Mode・GameRoom）：フレーム時間 約9.1ms → 約8.8ms（ぶれ ±1.5ms の範囲で差なし）、三角形 約129万 → 約135万、
ドローコール 約2,270 → 約2,410。
未確認：ビルド・ネットワーク・プレイ中の朝⇔夜の切り替えを目で見ること。夜の店の正面はまだかなり暗い。

## 2026/11/13｜画質の改善（カメラ・マテリアル・ベベル・ギミックのプレハブ・朝と夜の明かり）

ブランチ `art/restyle-20261113`。ゆせさんの指示書（05:00）と承認（05:23）。push はしていない。キャラのメッシュと町・鉱山は触っていない。
比較と重さ：`Docs/restyle_20261113/quality/index.html`（各段階を同じカメラ・1920×1080 で撮影。重さは Play Mode・GameRoom・エディタ上）。

0. **カメラ**（b1ebf7f）：Player のカメラでポストプロセスをオン・SMAA High（この2項目だけをコミット。ゆせさんの未コミットの変更は作業ファイルに残した）。
   タイトルのカメラにも SMAA。それまでゲーム中は ACES・Bloom・色調整が効いていなかった
1. **マテリアル**（be22b85）：テンプレ18個（ゴム・陶器・発光を追加）。全テンプレに微細な色ムラ（シェーダーの Color Variation）。
   ソファ・ぬいぐるみ・クッションは起毛の布。コード・持ち手・靴底はゴム、植木鉢・お椀は陶器（部品の名前の表）
2. **ベベル**（991451a）：配置ツール `Roomies/Art/Restyle/Bevel`（`RoomiesBevelBuilder`）。部品ごとに強・中・弱（表は部品の名前）。
   幅は実寸の短い辺に対する比率（強32%・中9%・弱2.5%、上限 9cm／3.5cm／8mm）。Transform と当たり判定はそのまま、メッシュだけ差し替え。
   部屋 327・タイトル 403 部品。三角形は約+24万
3. **ギミックのプレハブ**（0dfa940）：ベッド・冷蔵庫・クローゼット・ブラックジャック台・スロットの Visual だけをテンプレとベベルに。
   Slot.prefab で Unity が自動で足したスクリプトの値（reelLoopInterval、コードの既定値と同じ）はコミットに入れず、作業ファイルに残した
4. **明かりと朝・夜**：`RoomTimeOfDayLighting`（DayManager の IsNight を読むだけ。進行・通信には触らない）を GameRoom の
   「Roomies_TimeOfDay」に置いた（配置ツール `Material Finish/6 Time Of Day Lighting`）。朝はランプと照り返しを消し、窓の光と朝の画面の仕上げ
   （`RoomiesRestyleVolumeMorning`）に切り替える（1.5秒で移る）。夜はホワイトバランス 3→0、ハイライトの暖色を弱め、Bloom 0.45→0.35、
   ビネット 0.22→0.15、AO 1.1→0.9、照り返し約0.6倍、補助の光を少し白へ、壁を少し暗く

確認：コンパイルエラー0。各段階のエディタ撮影で白飛び・黒つぶれなし、HUD とメニューに仕上げがかからない、参照切れ0。Play Mode でエラーなし。
重さ（エディタ上）：フレーム時間 約6.9ms → 約9ms 前後（計測のぶれ ±1.5ms）、三角形 約105万 → 約129万、ドローコール 約2,210 → 約2,280。
未確認：ビルドでの見え方と重さ。プレイ中に実際に朝⇔夜が切り替わる場面は目で確かめていない（撮影ツールで朝・夜の両方を撮っただけ）。
ネットワーク（2人以上）での確認はしていない。朝の黄色いソファは外光の青みで少し緑寄りに見える。

## 2026/11/13｜仕上げ：接地感・つや・明暗・ACES・控えめな Bloom とビネット

ブランチ `art/restyle-20261113`。ゆせさんの依頼（04:36）。町・鉱山への付け替え（段階3）より先に行った。push はしていない。
メッシュ・ゲームのロジックは変えていない。glow_water.mat・Player.prefab・TMP のフォント（LiberationSans Fallback）の変更には触っていない。
比較は `Docs/restyle_20261113/material/index.html`（step6〜step10 の列を追加）。

1. **接地感**（aea2148）：SSAO 強さ 0.8→1.1・半径 0.45→0.35・直接光にも 0.45・サンプル高。URP にはライトごとの Contact Shadows がないため、
   吊りランプ・ちょうちん・タイトルの顔の明かりの影のバイアスを小さく（0.01 / 0.08）してすき間をなくし、ちょうちんにも影を付けた
   （配置ツール `Material Finish/4 Contact Shadows`）
2. **つや**（669fa80）：テンプレの親の Smoothness を下げた（木 0.10、プラスチック 0.18、塗装金属 0.20、金属 0.35、ガラス 0.75、
   コンクリート 0.05、アスファルト 0.06、屋根 0.08、葉 0.12、床の子 0.13、肌 0.16）。BobBody のつやは肌テンプレで決める
3. **明暗**（7da32a5）：吊りランプ 15→18、ちょうちん 6.5→4.5、台所 5→4、入口 1.6→0.8、電飾 2.2→1.5、照り返し約0.65倍、
   夜の環境光 0.5→0.3（DayManager と MainMenuRoomShowcase のインスペクター値）（配置ツール `Material Finish/5 Light Balance`）
4. **ACES**（12c0bc7）：Neutral→ACES、露出 0.6、コントラスト 0、彩度 +10、ホワイトバランス 3、ハイライトを少し抑える。
   タイトルの顔の明かり 3.5（青いキャラの白飛び対策）
5. **Bloom とビネット**：Bloom 強さ 0.7→0.45・しきい値 0.9→1.0、ビネット 0.30→0.22。Build Room の画面の仕上げの値も最終にそろえた
- 4・5 の配置ツールは Build Room などの作り直しのあとにも `RoomiesRestyleKit.End()` からかけ直す

確認：コンパイルエラー0。エディタの撮影で各ステップの夜・朝とも白飛び・黒つぶれなし、HUD とメニューに画面の仕上げがかからない。
未確認：Play Mode・ビルドでの見え方と負荷（影を落とす点光源が1つ増えた）。タイトルの青いキャラは ACES で少し水色寄り（白飛びはしていない）。

## 2026/11/13｜ポストエフェクトを弱め、質感のテンプレマテリアルを作って部屋とタイトルに付け替えた

ブランチ `art/restyle-20261113`。ゆせさんの返事「ポストエフェクト強すぎかも」「15個で作って」。push はしていない。
メッシュ・ゲームのロジックは変えていない。glow_water.mat・Player.prefab などの未コミットの変更には触っていない。

1. **ポストエフェクトを約半分に**（518b5e7）：ビネット 0.42→0.30、コントラスト 14→8、Bloom 1.25→0.7、スプリットトーンと
   Shadows/Midtones/Highlights を約半分。Build Room の値もそろえた
2. **テンプレ15個**（fe84447）：`Assets/_Materials/Templates/T_*.mat`。シェーダーは新しく作った `Roomies/Triplanar Lit`
   （物体の大きさに合わせて3方向から貼る。箱を伸ばしても模様が伸びない。動く物でも模様がずれない）。肌だけ URP Lit（Bobs.fbx に UV あり）。
   テクスチャは手続き（`_Art/Restyle/Textures/tpl_*`）。色は子マテリアル（マテリアルバリアント）で上書き
   （`Templates/Variants/テンプレ名/元の名前.mat`。名前を元と同じにしたのは、足音 FootstepAudio がマテリアル名で床を判定しているため）
3. **部屋とタイトルに付け替え**：配置ツール `Roomies/Art/Restyle/Material Templates/2 Apply To Room And Title`。
   Roomies_RoomRestyle と元の家の床・壁の部品だけ（GameRoom 684・タイトル 776）。プレハブのインスタンスは触っていない。
   BobBody.mat を肌テンプレの子にした（プレイヤーと NPC にも効く。プレハブは触っていない）。
   Build Room などで作り直したときも、`RoomiesRestyleKit.End()` から付け替え直す
- 比較：`Docs/restyle_20261113/material/index.html`（step4_softpp・step5_template を追加）
- 途中で unity-skills（8091）が止まった。Unity の再読み込みで 8090 に立ち直った（Unity は止めていない）

確認：コンパイルエラー0、シェーダーエラー0。エディタの撮影で夜・朝とも白飛び・黒つぶれなし、HUD は崩れていない、ピンク（参照切れ）なし。
未確認：Play Mode・ビルドでの見え方と負荷。町・鉱山・プレハブ（ベッド・冷蔵庫・家具・小物）はまだ元のマテリアル（段階3）。

## 2026/11/13｜プラスチック感を減らす（つや→質感→光）

ブランチ `art/restyle-20261113`。ゆせさんの依頼「プラスチック感がすごい」。ポストエフェクト（5d3c55b）の上に重ねた。push はしていない。
メッシュ・ゲームのロジックは変えていない。glow_water.mat・Player.prefab などの未コミットの変更には触っていない。
配置ツールは `Roomies/Art/Restyle/Material Finish/1〜3`（`RoomiesMaterialFinishBuilder`）。比較は `Docs/restyle_20261113/material/index.html`。

1. **つや**（e4a09c1）：布・紙・段ボール・壁・天井は Smoothness 0.02、ハイライトと映り込みを切る。木 0.14、床 0.18、塗装 0.16、
   プラスチック・家電 0.26〜0.3、金属 0.4〜0.45。町と共通の RoomiesArt の素材も 0.27→0.16。キャラ BobBody 0.52→0.24
2. **質感**（d19491d）：手続きで作ったテクスチャとノーマルマップ（`_Art/Restyle/Textures/finish_*`）を床・壁・天井・布・段ボールへ。
   URP のデカール（Screen Space、40m まで）を足し、床のしみ7・すり跡3、壁の下の黒ずみ9を GameRoom とタイトルに置いた
3. **光**：上向きの影なしスポットライト5つで床・ソファ・台所からの照り返しを足した。部屋を写す反射プローブ（箱投影・128、ベイク約2秒）。
   吊りランプの影の解像度を中にして影のふちを柔らかくした。ライトマップは使っていない（メッシュにライトマップ用 UV がなく、
   昼夜を DayManager が切り替えるため）
- `RoomiesRestyleKit.End()` の最後で 1・2 の素材の仕上げをかけ直す（Build Room などで素材を作り直しても消えない）
- 撮影ツールで、撮るあいだシェーダーの準備を待つようにした。タイトルの照明のまま好きな位置から撮れるようにした

確認：コンパイルエラー0。エディタの撮影で夜・朝とも白飛び・黒つぶれなし、HUD は崩れていない。
未確認：Play Mode・ビルドでの見え方と負荷（デカール19個・スポットライト5つ増）。反射プローブはシーンに保存された空と明かりの状態で焼いたもので、昼と夜の切り替えには追従しない。

## 2026/11/13｜画面の仕上げ（ポストエフェクト）を参考画像に寄せた

ブランチ `art/restyle-20261113`。ゆせさんの依頼「こういう見た目になるようにポストエフェクトかけて」。push はしていない。
変えたのは画面の仕上げの値と撮影ツールだけ。メッシュ・ライト・ゲームのロジックは変えていない。
未コミットのファイル（Player.prefab、glow_water.mat、Assets/Temp.meta ほか）は触らず、コミットにも入れていない。

- `RoomiesRestyleVolume`：トーンマッピング Neutral（ACES は明るい青が白く飛ぶので不採用）、露出 +0.5、コントラスト 14、彩度 −2、
  Bloom しきい値 0.8・強さ 1.25・広がり 0.8（暖色）、スプリットトーンと Shadows/Midtones/Highlights でハイライト暖色・シャドウ青紫、
  ビネット 0.42、ホワイトバランス 8/4
- `PC_Renderer` の SSAO：強さ 0.4→0.8、半径 0.3→0.45、直接光への影響 0.25→0.2
- 配置ツール `RoomiesRoomRestyleBuilder` の値も同じにした（Build Room を実行し直しても戻らない）
- 撮影ツール `Capture Shots`：UI を仕上げなしのカメラで上に重ねるようにした（ゲームの Overlay と同じ見え方）
- 前後の比較：`Docs/restyle_20261113/posteffect/index.html`（タイトル・夜HUD・リビング・朝）

確認：コンパイルエラー0。エディタの撮影で夜・朝とも白飛び・黒つぶれなし、HUD に仕上げがかからないことを確認。
未確認：Play Mode・ビルドでの見え方。タイトルは実行時に `MainMenuRoomShowcase` が自前の Volume（ビネット 0.26・被写界深度）を
優先度 20 で重ねるので、実際のタイトルのビネットは撮影より弱い。

## 2026/11/13｜ロビー作成失敗の診断ログを追加

- Steam初期化結果、ロビー作成時のApp ID・設定と失敗時の結果コードを記録。
- Editor.logではSteamの作成コールバックが失敗。結果コードがなく原因は未特定。
- Play Modeでの再現・コンパイル確認は未実施。

## 2026/11/13｜見た目を夜のルームシェア風に作り直した（部屋・HUD・タイトル）

ブランチ `art/restyle-20261113`（`fix/gameroom-ui-scene` 9dd3ae8 から切った）。ゆせさんの依頼「参考画像のデザインスタイルに作り直す」。
push はしていない。変えたのは見た目だけで、ゲームの仕組み・通信のコード・ギミックの役割は変えていない。
未コミットだった4件（Player.prefab、フォント2つ、Assets/Temp.meta）は触らず、コミットにも入れていない。

### 今回の変更
1. **部屋（GameRoom）**：配置ツール `Roomies/Art/Restyle/Build Room` で「Roomies_RoomRestyle」を置いた（何度実行しても同じ結果）
   - 黄色いソファ・こたつ・テレビ・パソコン机（画面に「バイト中…」）・棚（パチスロ台・招き猫）・台所（水槽・電子レンジ）・
     窓のネオン（ねこ「うえい」）・ダーツ・バスケのゴール・貼り紙「今週の目標」・段ボールとサメ・扇風機・観葉植物・床の散らかり
   - 明かり：吊りランプ（ここだけ影あり）・ちょうちん・台所の電球・ネオンや画面の色の光。元の天井灯2つは非表示
   - 床と壁のマテリアルを変えた（家の外側の壁も同じ色になる）。天井に内張りを足した
   - 元のソファ・机・ラグ・カーテン・床の継ぎ目・飾りのベッドは**消さずに非表示**（約40個）
   - 画面の仕上げ用の Volume「Roomies_PostProcess」（Bloom・色調・周辺減光）を置いた
   - メッシュ・マテリアル・テクスチャは `Assets/_Art/Restyle`・`Assets/_Materials/Restyle` に作る（外部素材は使っていない）
2. **ベッドと冷蔵庫**：`Roomies/Art/Restyle/Restyle Night Prefabs` で `Visual` の中だけ差し替えた
   （仮の見た目は非表示で残した。ルートのスクリプト・当たり判定・軸・アンカーはそのまま）
3. **HUD（GameRoomUI）**：`Roomies/UI/Restyle Game UI`。半透明の黒い面＋細い白フチ、文字は M PLUS Black。
   共同口座のカードを大きくし、残り日数だけ赤で大きく表示（「家賃支払いまであと 3日」）。「いまの目標」は貼り紙風。
   `UITheme` の MenuInk / MenuInkSoft / MenuEdge の色を変えた（ポーズ・家賃・夜バナーなどの面も同じ色に塗り替えた）
4. **タイトル（MainMenuSteam）**：`Roomies/Art/Restyle/Build Title Room` と `Roomies/UI/Restyle Title UI`
   - 背景の部屋に同じ小物と明かりを置いた（ベッドと冷蔵庫は見た目だけ）。空は本編の夜と同じ Cold Night
   - `MainMenuRoomShowcase`：実行時に作っていた補助ライト3つをやめ、空と外の光の値をインスペクターに出した
   - キャラ3人が**カメラに背中を向けていた**ので、こたつのまわりでカメラ向きに置き直し、構図を入口側からに変えた
   - 見出しを左上の1行にしてキーワードを黄色に、タグラインに紫の帯、「あそぶ」「部屋をつくる」を黄色にした
   - タイトルのカメラのポストプロセスを有効にした
5. 確認用のスクショのツール `Roomies/Art/Restyle/Capture Shots`（Play しない。撮るあいだだけ夜の空と見本の数字を当てて戻す）

### 確認状況
- コンパイル：エラー0
- **Play していない**。スクショは編集中のシーンを撮影用カメラで撮ったもの（`Docs/restyle_20261113/`。参考画像との比較は `compare_reference.jpg`）
- 配置ツールの中で、プレイヤーの出現位置5か所が新しい当たり判定に重ならないことを確かめた（重なりなし）
- **未確認**
  - 実際のプレイ画面。プレイヤーのカメラ（`Player.prefab`）はポストプロセスが無効なので、ゲーム中は Bloom などが効かない
    （`after_room_night_nopost.jpg` がその見え方。Player.prefab はゆせさんの作業中なので触っていない）
  - HUD の動き（残り1日で帯が赤く鼓動、金額の色）、ポーズ・家賃・収支・夜バナー・ロビー・参加画面の塗り替え後の見え方
  - 停電イベント中の見え方（明かりは消えるが、光るマテリアルは光ったまま）
  - 置いた家具（NetworkFurniture）と新しい小物の重なり、冷蔵庫の扉と段ボールの重なり
  - 負荷（部屋の描画が約760個増えた。影つきの点光源が1つ増えた）
  - EditModeテストは実行していない
- 気づいた点（触っていない）：GameRoom の冷蔵庫（NightFridge）は扉が北の壁を向いている（プレハブの扉は -Z 側、シーンでは 180度回してある）

## 2026/10/26｜ゲームオーバー画面と家賃の画面の重なりを直した

ブランチ `fix/gameroom-ui-scene` の続き。色・文言・フォントは変えていない（位置と余白だけ）。

### 今回の変更
1. **ゲームオーバー画面**：ボタンが理由の文の2行目に重なっていた（理由の枠 上から200〜340 と ボタン 266〜350 が同じ場所）
   - カードの高さ 460→560。見出し 50〜160、理由 176〜346（高さ170、34ptで3行入る）、ボタン 下から50（上から426〜510）
   - 値は `GameOverScreen` の定数にまとめ、配置ツール（`GameOverScreenBuilder`）も同じ値を使う
   - `GameOverScreen.prefab` に反映（シーンの上書きを適用。適用したのは今回の6か所だけ）
2. **家賃の画面**：「共有口座 ¥…」の行（上から292〜338）が進み具合のバー（317〜339）に重なっていた
   - 残高の行を上から316〜362、バーを381〜403へ。状態の行（438〜502）とも重ならない
   - 値は `RentPaymentUI` の定数にまとめ、組み立て（`EditorBuildUI`）も同じ値を使う。GameRoomUI.unity に保存
- 置いてある画面を作り直さずに直すメニュー `Roomies/UI/Fix Overlapping Layouts` を追加（何度実行しても同じ結果）

### 確認状況
- コンパイル：エラー0
- **Play Mode（ホスト1人）でスクショを撮って確認した**（表示は一時的な確認用メニューで出した。確認後に消した）
  - ゲームオーバー：理由2行・3行（¥123,456）とも、ボタンに重ならない
  - 家賃の画面：請求額 ¥123,456（6桁）・共有口座 ¥987,654 で、残高の行とバーが重ならない（確認中→支払い完了の両方）
- EditModeテストは今回は実行していない（位置と定数だけの変更）
- テストでできたセーブ（15:12 作成）は `roomies_save.json.bak-20261026-1512` に名前を変えて残した。スクショ（`_lay_*`）と `TempLayoutCheck.cs` は消した

## 2026/10/26｜前からの不具合3つを直した（家賃の画面・ゲームオーバーのメニューへ・夜バナーの見出し）

ブランチ `fix/gameroom-ui-scene` の続き。

### 原因と変更
1. **家賃の画面で NullReferenceException**（`RentPaymentUI.cs:149`）
   - 原因：文字の参照4つ（請求額・残高・状態・結果）が `[SerializeField]` でなく、組み立て（エディタ）で入れてもシーンに残らなかった
   - 4つを `[SerializeField]` にし、置いてある文字を名前で探して入れ直す `Roomies/UI/Fix Rent Payment Labels` を追加。
     GameRoomUI で実行して保存した（家賃の処理・見た目は変えていない）。空なら Awake で知らせる
2. **ゲームオーバー画面の「メインメニューへ」でタイトルに戻らない**（`GameOverScreen`）
   - 原因：ロビーを抜けて通信を止めるだけで、タイトルのシーンを読み込んでいなかった
   - ポーズの「メインメニューへ」（`EscMenuUI`）と同じ手順にした：ロビーを抜ける（無ければ通信を止める）→ 止まるのを待つ →
     タイトル（`menuSceneName`、既定 MainMenuSteam）を読み込む。セーブはどちらも触らない（負けたときの削除は `RunSaveManager`）
3. **夜バナーの見出しが出ない**
   - 原因：10/25 の `Roomies/UI/Fix Night Banner Title` が未実行で、見出しが高さ40px＋Ellipsis のまま消えていた
   - メッセージを GameRoomUI 向けに直し、GameRoomUI で実行して保存（自動サイズ20〜30・Overflow・高さ50px・本文の下端22px）。
     ☆★ は UI の文言に残っていない（♥・♠ のまま）

### 確認状況
- コンパイル：エラー0
- **Play Mode（BootScene→あそぶ→部屋をつくる→ゲーム開始、ホスト1人）で確認した**（日付送り・ゲームオーバーは一時的な確認用メニューで呼んだ。確認後に消した）
  - 夜バナー：見出し「冷蔵庫が壊れた」と本文が出た
  - 家賃の画面：¥500 →「引き落としを確認中…」→「支払い完了！」→ 4日目。エラーなし（Pause on Error で止まらない）
  - ゲームオーバー →「メインメニューへ」でタイトル（MainMenuSteam だけ）に戻り、通信も止まった。Console エラー0
- **未確認**：クライアント側で「メインメニューへ」を押したとき（2人でつなげないため。手順はポーズと同じ）、実際のマウス操作
- 見た目で気になった点（今回は触っていない）：ゲームオーバー画面のボタンが理由の2行目に重なっている。家賃の画面の「共有口座 ¥…」が進行バーに少し重なる
- EditModeテスト：245件中 231成功・13失敗・1スキップ。前からの13件と同じで、増えていない
- セーブ：テストでできたセーブは、ゲームオーバーで既存の処理（`RunSaveManager`）が消したので残っていない。前の `.bak` 2つはそのまま
- 確認用スクショ（`_fix_*`）と一時スクリプト `TempFixCheck.cs` は消した

## 2026/10/26｜ゲーム中のUIを別シーン（GameRoomUI）に分けた

ブランチ `fix/gameroom-ui-scene`（`fix/menu-title-play` 0520835 から切った）。ゆせさんの依頼「UIがマップの中にいて邪魔」→「ゲーム中を分ける」。

### 今回の変更
- 新しいシーン `GameRoomUI.unity` に、GameRoom から次のルートを移した（見た目・中身はそのまま）
  - `EventSystem`、`Canvas`（みんなの稼ぎ・共同口座の文字）、`HudThemer`（HUD）、`UI_DayScreens`（朝・収支・家賃・夜バナー）、
    `EscMenuUI`（ポーズ・設定・キー設定）、`GameOverScreen`、`ArrestCinematic`（逮捕演出）
  - シーンに埋め込まれていた角丸などの画像（Sprite 16・Texture 16・Material 2）も一緒に移った
  - `Canvas/SharedMoneyText` に付いていた NetworkObject（ネットワークの処理は付いていない）を外した。UIシーンはネットワークで同期しない
- 読み込み：GameRoom に `GameUISceneLoader` を置いた。ホストが NGO の `SceneManager.LoadScene(Additive)` で読み込む
  （NGO はあとから入った人にも読み込み済みのシーンを同期するので、各自で読むと2つになる。だからホストだけが読む）。
  ネットワークが無いときはその場で読む
- 参照：マップ→UI の参照（`DayManager` の5つ、`SharedMoneyManager.sharedMoneyText`、`NightEventManager.eventUI`）を、
  UIシーンの受け渡し口 `GameUIRefs`（ルート「GameUI」）から `WhenReady` で受け取る形にした。UI→マップは元からシングルトンなので変更なし
- `EscMenuUI` と `UIThemeBootstrap` の「シーンにありません」の確認を、UIシーンが読み込まれたときに行うようにした（GameRoom の読み込み時はまだ無いため）
- 配置ツール `Build Day Screens` / `Build Night Banner` の割り当て先を `GameUIRefs` にした。分割ツール `Roomies/UI/Split GameRoom UI` を追加
- Build Settings に GameRoomUI を追加（GameRoom の次）。AGENTS.md に決まりを追記

### 確認状況
- コンパイル：エラー0
- **Play Mode（BootScene→あそぶ→部屋をつくる→ゲーム開始）で確認した**（ホスト1人。ボタンは onClick の呼び出し、ポーズと日付送りは一時的な確認用メニューで呼んだ）
  - GameRoom と GameRoomUI が1つずつ読み込まれる。EventSystem は1つ。NGO のシーンイベント（Load→LoadComplete→LoadEventCompleted）で届いた
  - マップ側の参照7つがすべてつながった
  - HUD（日付・残り時間・共同口座・今日の目標）、ポーズ画面、夜バナー、今日の収支、朝の演出（4日目）、家賃の支払い（890→390）が出た
  - ポーズ →「メインメニューへ」でタイトルに戻り、GameRoomUI も外れた
  - Console：今回の変更によるエラーは0
- **未確認**
  - 2人目（クライアント）：Steam P2P は同じアカウント同士でつなげず、ビルド（7/30）も古いのでできなかった
  - ゲームオーバー画面・逮捕演出・みんなの稼ぎの一覧は出していない（参照は移しただけ）
  - 実際のキー入力（Esc・N など）
- 前からある不具合（今回は直していない）
  - 家賃の画面 `RentPaymentUI` が出るときに NullReferenceException（RentPaymentUI.cs:149）。文字の参照4つ（rentLabel など）が
    `[SerializeField]` でなく、10/23 にシーンの実体にしてから実行時は空のまま。家賃の処理自体は進む
  - ゲームオーバー画面の「メインメニューへ」はネットワークを切るだけで、タイトルへ移らない（ホストで確認）
  - 夜バナーの見出しが出ない（10/25 の `Fix Night Banner Title` が未実行のまま）
  - タイトルに2回目に戻ったとき「references runtime script in scene file」の警告が3つ（タイトルの UIPopIn など。今回の変更とは無関係）
- EditModeテスト：245件中 231成功・13失敗・1スキップ。失敗は前からの13件と同じで、増えていない
- 後始末：テストでできたセーブ（14:14 作成、Day 1・¥1,000）は `roomies_save.json.bak-20261026-1414` に名前を変えて残した。
  確認用スクショ（`Assets/Screenshots/_split_*`）と一時スクリプト `TempUISplitCheck.cs` は消した

## 2026/10/26｜タイトルの「あそぶ」が押せない・背景が古い箱の部屋のままだったのを直した

ブランチ `fix/menu-title-play`（`fix/ui-banner-continue-tests` f98c868 から切った）。

### 原因
1. **「あそぶ」が押せない**（`MenuThemer`）
   - 10/23 にメニューをシーンの実体にしたとき、組み立て（`EditorBuildUI`）をエディタ専用にした。
     ボタンの反応は組み立ての中で `AddListener` していたが、これはシーンに保存されない。
     そのため、実行中は「あそぶ」「もどる」「設定」が何もしなかった（10/25 の記録の「気になった点」のとおり）
   - 設定画面（`MainMenuSettingsUI`）も同じで、スライダーとボタンの参照・反応が実行時に空だった
2. **背景が箱の部屋**（`MainMenuRoomShowcase` / `MainMenuShowcaseBuilder`）
   - タイトルの背景は 8/3 に GameRoom の `Demo`（箱の部屋）をコピーしたもので、そのあと一度も作り直していなかった。
     9/5 に本編へ入れた街並み（`RoomiesNeighborhood`＝シェアハウスのリビング）は入っていなかった
   - 本編のプレイヤーの床は 約3.3（シェアハウス）。タイトルのキャラは古い箱の部屋の 5.72 に立っていて、
     街並みを入れると屋根に埋まる位置だった
3. **ボタンの位置ずれ**：組み立て中に登場アニメ（`UIPopIn`）を動かしていたため、
   飛び込み前の 46px 下にずれた位置がシーンに保存されていた。「部屋をつくる」がキャッチコピーに重なっていた

### 今回の変更
- `MenuThemer`：`Awake` の `WireUI` で、あそぶ／もどる／設定 の反応を結ぶ。`Start` で最初の表示（あそぶだけ）にする。
  設定ボタンと設定画面も `[SerializeField]` で持つ。参照が空のときだけ、組み立てで付けた名前で探す。
  登場アニメはエディタでは動かさない
- `MainMenuSettingsUI`：部品の参照を `[SerializeField]` にし、`Bind` で実行時に反応を結ぶ。
  `Initialize`（組み立て）はすでに置いてあれば作り直さない
- `MainMenuRoomShowcase`：カメラ位置などの数値を `[SerializeField]` に出した（リビングの中から写す構図）。
  当たり判定を背景全体で止める。太陽は Directional のライトだけを選ぶ（街灯のライトを拾わない）
- `MainMenuShowcaseBuilder`：GameRoom の `Roomies_EnvironmentArt`（`RoomiesNeighborhood` プレハブ）を、プレハブのまま上書きもそろえて置く。
  キャラはリビングの床（本編の Player と同じ Bob の高さ 4.18）に置く。コピーした部屋の当たり判定は外す
  （8/3 に消した pCube4 の巨大 MeshCollider 警告が戻らないように）
- `MainMenuSteam.unity`：上の組み立て（版 7）と `Roomies/UI/Build Menu` を実行して保存。
  「続きから」ボタンの位置（10/25 の変更）もこれで反映された

### 確認状況
- コンパイル：エラー0（警告は既存と同じ種類。`FindObjectsSortMode` の非推奨が `MainMenuRoomShowcase` にも1つ増えた）
- **Play Mode（BootScene から）で確認した**（UnitySkills の REST 経由。クリックは `Button.onClick` を呼び出して代用）
  - タイトルの背景がシェアハウスのリビング（本編と同じ家）になった
  - 「あそぶ」→ 部屋をつくる／部屋にはいる／もどる が出る。「もどる」で戻る
  - 「設定」→ 設定画面が開く
  - 「部屋をつくる」→ ロビー（ルームコード表示）→「ゲーム開始」→ GameRoom が読み込まれ DAY 1 が始まる。Console エラー0
- **未確認**
  - 実際のマウスでのクリック（onClick を直接呼んだだけ）
  - 設定画面のスライダーを動かしたときの保存（開くところまで）。
    エディターの PlayerPrefs は 感度0.05・マスター音量0 になっていた（今回は触っていない。前からの値）
  - ビルドした exe での表示
  - タイトルのキャラ3人は背中を向けている（8/3 からの向きのまま。今回は変えていない）
- EditModeテスト：245件中 231成功・13失敗・1スキップ。失敗は `RoomiesRegressionTests` のネットワーク系13件で、
  10/23 の報告ファイルの13件と同じ（10/25 の修正は Unity で実行されておらず、直っていなかった）。今回の変更とは無関係なので触っていない
- 後始末：動作確認でできたセーブ（9:49 作成、Day 1・¥1,000）は `roomies_save.json.bak-20261026` に名前を変えて残した。
  診断用のスクショ（`Assets/Screenshots/_diag_*`）は消した
- 作業ツリーの自分以外の差分（`Player.prefab`、`LiberationSans SDF - Fallback.asset`）はコミットに混ぜていない

## 2026/10/25｜夜バナーの見出し・□の記号・「続きから」ボタン・EditModeテストを直した（コードのみ）

ブランチ `fix/ui-banner-continue-tests`（`fix/bob-eye-black` 6f72747 から切ったので、Bobの目の修正も含む）。

### 今回の変更
1. **夜バナーの見出しが消える**（`NightEventUI`）
   - 原因：見出しの枠が高さ40pxで、M PLUS の日本語1行（30px＋行間）が収まらず、
     `Ellipsis`（はみ出すと行ごと消す）で見出しが丸ごと消えていた
   - 枠を50pxにし、自動サイズ（20〜30）＋ `Overflow`（消さない）に変更。本文の下端を22pxへ
   - すでにシーンに置いてあるバナーを作り直さずに直すメニュー `Roomies/UI/Fix Night Banner Title` を追加
2. **☆が□になる**
   - 既定の `MPLUSU-Bold SDF` は静的アトラス（5770字）。元の ttf にも ☆★ が無く、予備の LiberationSans にも無い
   - UIの文字列（.cs の文字列と .unity/.prefab の m_text）を全部調べ、□になるのは ☆（夜バナー）と ★（ブラックジャックの SPECIAL WIN）だけだった
   - ☆→♥、★→♠ に置き換えた（どちらも予備の LiberationSans にある。♪ も同じく予備フォントで出ている）
3. **「続きから」ボタン**（`MenuThemer` / `MainMenuManager`）
   - 原因：ボタンがメニューを作り直す前の古い `HostButton` の複製のまま（青い四角・中央）だった
   - `Roomies/UI/Build Menu` で「あそぶ」の右（同じ高さ・ピル型・ぶどう色）に置き直すようにした。
     あそぶ を押して部屋の選択に移る間は隠す
   - 2行目（セーブの内容）は `<size>` で小さく出す。大きさは `MainMenuManager.continueSummaryScale`
4. **EditModeテストの失敗**（`D:\Bonchan\Roomies_save_reports\editmode-failures-20261023.md` の案どおり）
   - `RoomiesRegressionTests`（13件）：EditMode では NGO のメッセージ型が登録されず `StartHost` が失敗していた。
     `OneTimeSetUp` で登録し、`OneTimeTearDown` で空に戻す
   - `MiningSceneConfigurationPassesExistingValidation`（1件）：閉鎖で非表示にした買取機に `CanReach` が「届く」と
     判定していた。非表示の対象は届かない判定にした
   - UnitySkills パッケージ自身のテスト（1件）は Roomies のコードと関係ないので直していない

### 確認状況
- `dotnet build`（Assembly-CSharp / Assembly-CSharp-Editor / Roomies.RegressionTests）… エラー0
- **未確認**：Unity エディターに接続できなかった（unity-mcp は「Connection revoked」、UnitySkills のサーバーは
  8090〜8093 のどれも応答なし）。エディターは閉じないよう指示があったので、以下はまだやっていない
  - `Roomies/UI/Fix Night Banner Title`（GameRoom）と `Roomies/UI/Build Menu`（MainMenuSteam）の実行とシーン保存。
    **これをやるまでシーンの見た目は直っていない**
  - Play Mode でのスクショ、EditMode テストの実行（直したつもりの14件が通るかは未確認）
- 気になった点（未確認）：`MenuThemer` の「あそぶ」「もどる」の反応は `AddListener` で付けていて、シーンに保存されない。
  実行中に「あそぶ」を押しても反応しない可能性がある。Play Mode で確かめる必要がある
- 作業ツリーに自分の変更ではない差分が残っている（`Player.prefab`、`LogoSerif SDF.asset`、
  `LiberationSans SDF - Fallback.asset`）。コミットには混ぜていない

## 2026/10/24｜NPCとメニューのBobの目を黒にした

### 今回の変更
- 警察・売人・依頼人（`*_Placeholder.prefab`）の目（`Bobeye1` / `Bobeye2`）が、FBX付属の白い材質 `standardSurface2` を直接使っていたので、`BobEye.mat`（黒）に差し替えた
- `Bobs.fbx` の取り込み設定で、付属の目の材質 `standardSurface1` を `BobEye.mat` へリマップした
  - メニュー背景のキャラ（`MenuRoomShowcase/MenuRoomie_1〜3`）と、GameRoom に置いてある `Bobs` の目が黒になる
- プレイヤー（`Player.prefab`）はもともと目を `BobEye` に上書きしていたので変わらない

### 変更ファイル
- 変更：`Assets/_Prefabs/Smuggling/Police_Placeholder.prefab` / `Dealer_Placeholder.prefab` / `Giver_Placeholder.prefab`（目の材質の参照だけ）
- 変更：`Assets/_Models/Bob/Bobs.fbx.meta`（`externalObjects` に1件）

### 重要な仕様
- `bob_rig_mG.fbx` にはリマップを入れていない。NPCプレハブが付属材質を直接参照しているため、リマップすると参照が切れる（試して null になるのを確認した）
- 体の材質は変えていない（目だけ）

### 確認状況
- Unity上で材質の参照：**確認済み**（GameRoom の警察2体・売人・依頼人・`Bobs`、MainMenuSteam の3体の目がすべて `BobEye`）
- 撮影用の描画で目が黒く写ること：確認済み
- **Play Modeでの見た目は未確認**（NPCの実行時の見た目・メニュー背景）

## 2026/10/23｜UIの実体化（その2：HUD・メニュー/ロビー・ポーズ/設定）

残っていた大きい3つを実体化した。これでコードから実行時に組み立てるUIはほぼ無くなった。

### 今回の変更
1. **HUD**（`HudThemer`）
   - 組み立てを `EditorBuildUI()` に移し、参照を `[SerializeField]` に
   - 配置ツール `Roomies/UI/Build HUD`。既存の `DayText` / `Timer Text` /
     `SharedMoneyText` も組み立て時に中へ移すので、そのままシーンに残って直せる
   - 「いまの目標」に**今日のおねがいの進み具合**を出すようにした
2. **メニューとロビーの見た目**（`MenuThemer`）
   - 同じやり方で実体化。配置ツール `Roomies/UI/Build Menu`（MainMenuSteamシーン）
3. **ポーズ・設定・キー設定**（`EscMenuUI`）
   - ボタンの反応（onClick）とラムダはシーンに保存できないので、
     **組み立て（`EditorBuildUI`）と実行時の結び直し（`WireUI`）の2本立て**にした
   - `WireUI` は部品を**名前で**探して参照と反応を付け直す。名前が2つの約束になる
   - キー設定の一覧（`Dictionary<GameAction, TMP_Text>`）も名前から組み直す
   - 背景のぼかしは「いまの画面を写したもの」なので実行時のままにした
   - 配置ツール `Roomies/UI/Build Pause Menu`
4. **実行時生成をやめた**
   - `UIThemeBootstrap` は作らなくなり、無いときにエラーを出すだけになった
   - `EscMenuUI` のシーンロード時の自動生成も削除
5. AGENTS.md の「実体化の進み具合」を更新

### 確認したこと
- `dotnet build` … Assembly-CSharp / Assembly-CSharp-Editor どちらもエラー0
- Unity の `compile/status` … 成功・エラー0件、コンソールにもエラーなし
- 3つの配置ツールを実行し、シーンに以下ができたことを確認
  （`HudThemer/HudCanvas/StatusCard`・`ObjectiveCard`、`MenuThemer` と
  `Canvas/MainMenuPanel/PlayButton`、`EscMenuUI/EscMenuCanvas/Overlay/MenuCard`）
- `DayText` が `HudCanvas/StatusCard` の下へ移ったことを確認
- 参照の割り当て（`timerFillBar` / `objectiveLabel` / `playButton` / `overlayGroup` など）を
  シーンのテキスト上で確認
- `WireUI` が名前で探す部品（`MoveForwardButton`〜`EmoteButton`、`マウス感度Slider`、
  `マスター音量Slider`、`画面モードButton`、`解像度ValueBackground`、
  `グラフィック品質ValueBackground`、`カメラの揺れButton`、`KeybindButton`、
  `ResetButton`、`BackButton`、`Dialog/CancelButton`・`ExecuteButton`）が
  すべてシーンに存在することを確認（UnityはYAMLで日本語名を \uXXXX で書く）
- GameRoom と MainMenuSteam の両シーンを保存

### まだ確認していないこと
- **Play Modeでの見た目・動作は未確認**。とくにポーズ画面は結び直しの仕組みが新しいので、
  ESCで開く・設定のスライダーとボタン・キー設定の変更・確認ダイアログを
  一通り触って確かめる必要がある
- ロビーの参加者の行はまだ実行時に作っている（人数が実行時に決まるため）。
  シーンに置いた見本をコピーする形にしたい
- `CharacterCloset` の見た目、`MiningFeedback` の演出、`NetworkFurniture` の `Visual` は未着手


## 2026/10/23｜遊びの中身：寝る仕組みと「今日のおねがい」を追加

3日ごとの家賃だけだと日ごとの変化が無かったので、夜の終わり方と、その日の目標を足した。

### 今回の変更
1. **寝る仕組み**（`Bed` / `SleepManager`）
   - 夜にベッドへ E で寝る。寝ている間は動けない（もう一度 E で起きる）
   - **全員が寝たら残り時間を待たずに朝になる**。寝るたびに「あと○人で朝」と告知
   - 朝まで寝た人は、その朝のあいだ体が軽い（既定 1.15倍・180秒）
   - 1人で遊んでいるときも寝たら朝になる（`Allow Solo Skip` で切れる）
   - `PlayerMovement` に `SetSleeping()` と `TeleportTo()` を追加
   - `DayManager.ServerSkipToMorning()` を追加（夜のあいだだけ効く）
2. **今日のおねがい**（`DailyRequestManager`）
   - 朝に1つ出る目標。達成で共同口座にボーナス（できなくても罰は無い）
   - 5種類：¥○稼ぐ／配達○件／ギャンブル○回勝つ／家具○個／全員で寝る
   - 1日目は「稼ぐ」「配達」だけ。必要数は日が進むと上がる（既定1.15倍ずつ）
   - 進み具合は入金の**理由**（`SharedMoneyReason`）を見て数える。
     新しい稼ぎ方を足しても、正しい理由で入金すればそのまま数えられる
   - `SharedMoneyReason` に `DailyRequest` を追加
3. **シーンへ実体で配置**（AGENTS.mdの規約どおり）
   - `Assets/_Prefabs/Night/Bed.prefab`（`Visual/Placeholder` ＋ `Anchor_Sleep`）
   - 家の西側の壁ぎわに5台（`Beds`）、`SleepManager`、`DailyRequestManager`
   - 置き直しは `Roomies/Night/Rebuild Bed Prefab` と `Place Beds In Open Scene`
4. 説明を `Assets/_Scripts/Night/SLEEP_AND_REQUESTS.md` に置いた

### 確認したこと
- `dotnet build` … Assembly-CSharp / Assembly-CSharp-Editor / RegressionTests すべてエラー0
- Unity の `compile/status` … 成功・エラー0件、コンソールにもエラーなし
- 配置ツールを実行し、`Beds/Bed 1`〜`Bed 5`（x=14.3・z=15.2〜21.4・床 y=3.3）、
  `SleepManager`、`DailyRequestManager` がシーンにできたことを確認。シーンを保存
- ベッドの位置は家の内側（壁は x 13.1〜22.8 / z 14.0〜23.5）に収まる数値になっている

### まだ確認していないこと
- **Play Modeでの動作は未確認**。寝る・起きる・全員で朝になる・ぐっすり・
  おねがいの抽選と達成、どれも実際に動かしていない
- **ベッドの見た目は目で見ていない**。家の屋根があってシーンビューの撮影では中が映らなかった。
  数値上は部屋の中だが、他の物と重なっていないかは Game View か手でシーンを見て確認が必要
- 寝ている間の見た目（画面を暗くするなど）は無い。立ったまま動けなくなるだけ
- **おねがいの進み具合がHUDに出ない**。告知バナー（朝・半分・達成）だけ。
  HUDを実体化したら `DailyRequestManager.StatusText` を1行出すとよい


## 2026/10/23｜負けたらセーブを消すようにした

### 今回の変更
- 家賃を払えずゲームオーバーになった時点で、ホストのセーブを消すようにした
  （`RunSaveManager`）。「負ける直前」から何度もやり直せてしまう状態を無くすため
- ゲームオーバー画面の「もう一度」でやり直したときは、そこからまた保存が始まる
- 切りたいときは `RunSaveManager` の `Delete Save On Game Over` を外す
- `SAVE.md` の説明を直した

### 確認したこと
- `dotnet build Assembly-CSharp.csproj` … エラー0
- Unity の `compile/status` … 成功・エラー0件、コンソールにもエラーなし

### まだ確認していないこと
- **Play Modeでの動作は未確認**。実際に家賃を払えずに負けてセーブが消えるところは見ていない


## 2026/10/23｜UIの実体化（その1：朝・収支・家賃・夜バナー・みんなの稼ぎ）

Play Modeに入らないと存在しなかった画面を、シーンに置いて触れるようにしていく作業の1回目。

### 今回の変更
1. **5つの画面をシーンの実体にした**
   - 朝の演出（`DayTransitionUI`）、今日の収支（`DayResultUI`）、家賃の支払い（`RentPaymentUI`）、
     夜イベントのバナー（`NightEventUI`）、みんなの稼ぎ（`PlayerEarningListUI`）
   - 組み立てコードは各クラスに `EditorBuildUI()` として `#if UNITY_EDITOR` で残した
     （実行中は動かない。置き直したいときだけ配置ツールから呼ぶ）
   - 中身の参照を `[SerializeField]` にして、シーンに保存されるようにした
   - 文字・色・位置がインスペクターとシーンビューで直せるようになった
2. **配置ツールを追加**（`RoomiesDayScreenBuilder`）
   - `Roomies/UI/Build Day Screens` … 3画面を `UI_DayScreens` の下に置き、`DayManager` へ割り当て
   - `Roomies/UI/Rebuild Day Screens` … 作り直す（手で直した位置は戻る。確認ダイアログあり）
   - `Roomies/UI/Build Night Banner` … バナー＋`NightEventManager`＋`FurnitureEditController`
   - `Roomies/UI/Build Earning List` … みんなの稼ぎ
3. **実行時生成をやめた**
   - `DayManager` と `NightEventManager` が作っていた分を削除。無いときはエラーで知らせる
   - これまで実行時に作られていた `NightEventManager` と `FurnitureEditController` も
     シーンに実体として置いた
4. AGENTS.md の「実行時に作らない」へ、実体化の済み・未をまとめ直した

### 確認したこと
- `dotnet build` … Assembly-CSharp / Assembly-CSharp-Editor / RegressionTests すべてエラー0
- Unity の `compile/status` … 成功・エラー0件、コンソールにもエラーなし
- 配置ツールを実行し、シーンに以下ができたことを確認
  （`UI_DayScreens/DayTransitionUI/DayTransitionCanvas`、同 `DayResultUI`・`RentPaymentUI`、
  `UI_DayScreens/NightEventUI/NightEventCanvas`、`Canvas/EarningListCanvas`、
  `NightEventManager`、`FurnitureEditController`）
- `DayManager` の `transitionUI` / `resultUI` / `rentPaymentUI`、`NightEventManager` の
  `eventUI` がシーンのテキスト上で割り当て済みになっていることを確認
- GameRoom シーンを保存

### まだ確認していないこと
- **Play Modeでの見た目・動作は未確認**。5画面とも実際に出していない。
  Screen Space Overlay はシーンビューに映らないので、Game Viewで見るまで分からない
- 置き直しが必要になったら `Rebuild Day Screens` で作り直せる（位置の調整は戻る）
- **まだ実体化していないUI**：HUD（`HudThemer`）、ロビー（`LobbyUIManager`）、
  ポーズ・設定（`EscMenuUI`）。ここが一番大きく、壊れたときの影響も大きいので、
  今回の5画面をGame Viewで確かめてから手を付ける
- `CharacterCloset` の見た目、`MiningFeedback` の演出、`NetworkFurniture` の `Visual` も未着手


## 2026/10/23｜セーブ（続きから）を追加

### 今回の変更
1. **ホストの端末に部屋の進行を保存するようにした**
   - 保存場所は `Application.persistentDataPath/roomies_save.json`（1枠・オートセーブ）
   - 一時ファイルへ書いてから置き換えるので、保存中に落ちても前のセーブは壊れない
   - 保存するもの：Day・朝/夜・残り秒・共同口座・家賃の上乗せ・置いてある家具・参加者の所持金
   - 参加者は**名前で**覚える。保存は部屋の状態だけなので、**1人でも友達と一緒でも**
     同じ続きから始められる（誰がいたかは再開の条件にしない）
2. **メインメニューに「続きから」ボタンを追加**
   - セーブがあるときだけ出る。ボタンにDay・時間帯・共同口座の額が出る
   - 「ホスト」（はじめから）を押したときは前のセーブを読み込まない（ファイルは消さない）
   - 参加する側は自分のセーブを使わない（ホストの続きで遊ぶ）
3. **実体として置いた**（AGENTS.mdの「実行時に作らない」に合わせた）
   - GameRoom に `RunSaveManager`、MainMenuSteam に `ContinueButton`
   - 置き直しは `Roomies/Save/Build Save Manager` と `Roomies/Save/Build Continue Button`
   - ボタンは `HostButton` を複製して作るので見た目がそろう。位置はシーンで動かせる
   - 保存間隔・所持金を戻すかどうかは `RunSaveManager` のインスペクターで変えられる
4. 既存スクリプトへの追加
   - `DayManager.ServerApplySavedState` … Day・時間帯・残り時間・家賃上乗せを戻す
   - `DayManager.ServerSpawnFurniture` … セーブにあった家具を場所ごと置き直す（代金は引かない）
   - `SharedMoneyManager.ServerRestoreBalance` … 残高を戻す（入出金の履歴とは別扱い）
   - `PlayerNameDisplay.PlayerName` と `ServerPlayerNamed` … 名前が届いたら所持金を戻すため
5. 説明は `Assets/_Scripts/Save/SAVE.md` に置いた

### 確認したこと
- `dotnet build` … Assembly-CSharp / Assembly-CSharp-Editor どちらもエラー0
- Unity の `compile/status` … 成功・エラー0件、コンソールにもエラーなし
- `Roomies/Save/Build Save Manager` を実行し、GameRoom に `RunSaveManager` が1つ置かれた
- `Roomies/Save/Build Continue Button` を実行し、`Canvas/MainMenuPanel/ContinueButton` が
  HostButton の真上（y=136・幅360×高さ96）に置かれ、`MainMenuManager` の
  `continueButton` / `continueSummaryText` へ割り当てられたことをシーンのテキストで確認
- 両方のシーンを保存した

### まだ確認していないこと
- **Play Modeでの動作は未確認**。保存・読み込み・家具の復元・所持金の復元・
  ボタンの表示はどれも実際に動かしていない
- ボタンの**見た目は未確認**（Screen Space Overlay のためシーンビューに映らない）。
  位置は数値で確かめただけなので、Game Viewで見て必要なら動かす
- ゲームオーバーの瞬間は保存しないので、続きは「負ける直前」から始まる。
  この挙動でよいかは要判断
- セーブを消すUIはゲーム内に無い（Unityのメニューからのみ）


## 2026/10/23｜無音の効果音を全部埋め、ロビーの音を分け、家具にギミックを付けた

### 今回の変更
1. **無音だったキーを無くした**
   - コードは鳴らしているのにファイルが無いキーを洗い出し、Audiostockから8本取得して配置
     （`slot/fever` `blackjack/blackjack` `blackjack/deal` `blackjack/push`
     `rent/paid` `ui/logo` `ui/emote` `ui/lobby`）
   - 既にある音で足りるものは流用（`furniture/place`←`drop/medium`、
     `furniture/pickup`←`drop/light`、`rent/failed`←`night/trouble`）
   - 採掘の4つ（`mining/hit` `break` `sale` `warning`）は `Assets/_Audio/Mining/` の
     生成プレースホルダを `Resources/Audio/mining/` へ複製。採掘を開放するときに本物へ差し替える
   - 出典は `Assets/_Audio/CREDITS.md`、用途は `Assets/Resources/Audio/README.md` に追記
2. **ロビーの決定音をメニューと別にした**
   - `UIButtonJuice` に `Sound Key Override` を追加（インスペクターで画面ごとに音を変えられる）
   - ロビーのボタンには `ui/lobby` を当てる（戻る・退出はキャンセル音のまま）
3. **置いてある家具に「押して使える」ギミックを追加**（`FurnitureGimmick`）
   - 自販機・エナドリ冷蔵庫 … ¥120 で飲み物。30秒 移動速度1.25倍
   - コーヒーメーカー … ¥80。25秒 1.15倍＋寝不足が消える
   - ちょきんばこ … 自分の所持金を共同口座へ入れる
   - アーケード機 … ¥50で1プレイ。当たると ¥50〜250 が共同口座へ
   - 招き猫 … 1日1回、¥0〜120 が出ることがある
   - 支払い・抽選はすべてサーバー側で判定し、近くにいるかも確認する（`HomeAppliance` を継承）
   - 金額・効果時間・クールダウンは全部インスペクターで変えられる（AGENTS.mdの規約どおり）
   - `Tools/Roomies/家具ネットワーク設定を修復` が `NetworkFurniture.prefab` へ
     自動で付けるようにした（何度実行しても同じ結果）
   - 一時的な速度変化のために `PlayerMovement.ApplyTemporarySpeed(倍率, 秒)` を追加

### 確認したこと
- `dotnet build` … Assembly-CSharp / Assembly-CSharp-Editor どちらもエラー0
- Unity の `compile/status` … 成功・エラー0件、コンソールにもエラーなし
- `Roomies/Audio/Rebuild Sfx Levels` を実行し、`SfxLevels.asset` に新しいキーの行が入った
- `Tools/Roomies/家具ネットワーク設定を修復` を実行し、`NetworkFurniture.prefab` に
  `FurnitureGimmick` が付いたことをプレハブのテキストで確認
- 効果音のキー総なめ … `GameAudio` が引くキーに対応するファイルが全部あることを確認

### まだ確認していないこと
- **Play Modeでの動作は未確認**。ギミックの各効果（飲み物の速度アップ、ちょきんばこ、
  アーケード、招き猫）、ロビーの音、新しく入れた8本の鳴り方はどれも実際に鳴らしていない
- 新しい8本は**試聴していない**（タイトルと用途タグで選んだだけ）。合わなければ
  `Assets/Resources/Audio/` の同じ名前のファイルを差し替えるだけでよい
- 採掘の `mining/*` は生成音のままで、本物ではない
- Audiostockのライセンス範囲（Steam配布・契約終了後）は未確認のまま


## 2026/10/23｜指摘7件の修正（夜BGM・家具の埋まり・マップ外・トランポリン・結果音・ドア・NPCの歩き）

### 今回の変更
1. **警察がAポーズのまま滑る**（原因を特定）
   - NPCは `Bobs.fbx` を使っており、そのアバターが Humanoid として有効になっていなかった
     （`isHuman = False`）。そのためコントローラーを割り当てても再生されていなかった
   - NPCのモデルを**プレイヤーと同じ `bob_rig_mG.fbx` に差し替え**た（`Visual/ModelRoot` の中だけ交換）。
     いまは `isHuman = True` で、同じ `Bob_animation.controller` が動く
   - 体の色（警察=青・売人=黒・運び屋=茶）は差し替え後も当て直している
2. **夜のBGMが鳴らない**
   - イベント（朝・夜の切り替え）頼みだったため、取りこぼすと曲が変わらないままだった
   - **0.5秒ごとに時間帯を見て曲を合わせ直す**ようにした（取りこぼしても必ず追いつく）
   - フェード中に音量を上書きして戻してしまう不具合も直した
   - 曲が未割り当てのときは警告を出す。夜の音量を 0.40→0.55、朝を 0.45→0.50 に上げた
3. **買った家具が床に埋まる**
   - 配達地点が y=1.93（家の床 3.3 より下）だったため、そのままの高さで出ていた
   - 生成直後に**真下の床を探して載せ直す**ようにした（`ServerPlaceOnGround`）
4. **マップの外に出られる**
   - 遠景の地面を広げたことで柵の外へ歩けてしまっていた
   - 見えない壁を追加（`Roomies/Environment/Build Map Boundary`。x±39.3 / z±24・高さ14m）
5. **トランポリンに固有の機能**
   - 家具の効果に `Bounce` を追加し、トランポリンに割り当て（高さ6m）
   - 上に乗ると跳ねる（`PlayerMovement.OnControllerColliderHit` で判定）。跳ねる音も鳴る
6. **スロット・ブラックジャックの結果で音を変える**
   - スロット：WIN / MISS / FEVER WIN で別の音
   - BJ：勝ち・負け・引き分け・ブラックジャックで別の音
7. **ドアの開け閉めの音**を追加

### 変更ファイル
- 変更：`NpcMotionSetup`（モデルごと差し替えるツールに）、`GameMusic`、`NetworkFurniture`、
  `DayManager`、`SlotMachine`、`BlackjackTable`、`DoorInteract`、`PlayerMovement`、
  `FurnitureItem`、`FurnitureCatalog`、`SfxLevelsBuilder`
- 新規：`Assets/_Scripts/Editor/RoomiesBoundaryBuilder.cs`
- 新規（音源6本）：`slot/lose`、`blackjack/win`、`blackjack/lose`、`door/open`、`door/close`、
  `furniture/bounce`
- 変更：NPCプレハブ3体、`Assets/_Scenes/GameRoom.unity`（見えない壁・NPC差し替え・保存済み）

### 確認状況
- Unityでのコンパイル：**確認済み**（エラー0）
- Console：**確認済み**（エラー0）
- NPCのアバター：**確認済み**（`isHuman = True`、`bob_rig_mGAvatar`、`Bob_animation`、4体とも
  `CharacterModel` に差し替わっている）
- 見えない壁：**確認済み**（`Roomies_Boundary` がシーンにある）
- 音源6本：**確認済み**（長さ1.0〜2.6秒で配置）
- **Play Modeでの確認は未実施**：夜BGMが鳴るか、家具が床に載るか、壁で止まるか、
  トランポリンで跳ねるか、各結果音の鳴り分けは未検証

### まだ音が入っていないキー（無音で素通り）
`slot/fever`、`blackjack/push`、`blackjack/blackjack`、`blackjack/deal`、
`furniture/pickup`、`furniture/place`、`rent/paid`、`rent/failed`、`ui/emote`、`ui/logo`、`mining/*`

## 2026/10/23｜電車の音を電車に追従させ、CLOSEDの紙をシャッターへ移した

### 今回の変更
- **電車の通過音が動かない問題を直した**
  - これまでは線路の中ほどで1回鳴らすだけだったので、電車が走っても音は同じ場所から聞こえていた
  - 電車の子に `AudioSource`（`Pass sound`）を置き、そこから鳴らすようにした。**音も電車と一緒に動く**
  - 3D設定：spatialBlend 1／Linear減衰／最小25m・最大260m（遠い線路は380m）／
    ドップラー0.6（通り過ぎるときに音程が変わる）
  - 通過中はループ再生し、通り過ぎたら止める。音量は設定画面の効果音ボリュームを毎フレーム反映
- **「CLOSED」の紙をシャッターに貼り替えた**
  - 以前は看板（ONE MORE ROCK / ONE MORE?）の上に貼っていた
  - いまはシャッターの面にテープで貼ってある。入口の小看板の文字は空にして二重表示をやめた
  - 看板に貼った紙が残っていれば剥がす処理も入れた（作り直しで古い紙が残らない）

### 変更ファイル
- 変更：`Assets/_Scripts/Environment/BackdropTrain.cs`（AudioSourceから鳴らす方式へ）
- 変更：`Assets/_Scripts/Editor/RoomiesBackdropBuilder.cs`（電車にAudioSourceを付ける）
- 変更：`Assets/_Scripts/Editor/MiningClosedGateBuilder.cs`（紙をシャッターへ）
- 変更：`Assets/_Scenes/GameRoom.unity`（置き直し・保存済み）

### 重要な仕様
- 音の口はシーンに置いた実体。実行時には作らない（AGENTS.mdの「実行時に作らない」に合わせた）
- 音量は `BackdropTrain` の Pass Volume（近0.7／遠0.35）と `SfxLevels.asset` の両方で調整できる
- 紙の位置・大きさは `MiningClosedGateBuilder.AddPaperNotice` の引数で変えられる

### 確認状況
- Unityでのコンパイル：**確認済み**（エラー0。`dotnet build` も両アセンブリともエラー0）
- Console：**確認済み**（エラー0）
- 音の口：**確認済み**（両方の電車に `Pass sound` があり、クリップ割り当て・spatialBlend 1・
  ドップラー0.6・最大距離260mが入っている）
- 紙の位置：**確認済み**（シーンビューでシャッター面に「CLOSED」が貼られ、
  入口の小看板が空になっていることを目視）
- **Play Modeでの確認は未実施**：音が電車と一緒に動くか、音量とドップラーの体感は未検証

### 注意
- gitでブランチを切り替えるとシーンファイルが書き換わり、Unityに
  「The open scene(s) have been modified externally」ダイアログが出る。
  未保存の変更が無い状態なら Reload で問題ない

## 2026/10/22｜投げた物の音を「落ちてぶつかった時」に変え、重さで鳴り分けるようにした

### 今回の変更
- **手を離した瞬間に鳴らすのをやめた**（`DropServerRpc` から音を外した）
- 代わりに `CarryableObject.OnCollisionEnter` で判定し、**ぶつかった場所から鳴らす**
  - サーバーだけが判定して全員へ配る（物理はサーバーが持っているため）
  - 持っている間は鳴らさない。一定速度未満（既定1.6m/s）でも鳴らさない
  - 転がって連続で鳴らないよう、0.18秒の間隔を空ける
- **重さ（`weightLevel`）で音を変える**
  - 1 → `drop/light`（ウッドブロック）／2〜3 → `drop/medium`（バン）／4以上 → `drop/heavy`（ダンベル）
  - 重いほどピッチが下がる（1.12 → 0.7まで）、ぶつかった勢いで音量が変わる（0.45〜1.0）
- 旧 `player/drop` は削除し、`drop/medium` へ移した

### 変更ファイル
- 変更：`Assets/_Scripts/CarryableObject.cs`
- 新規：`Assets/Resources/Audio/drop/{light,medium,heavy}.wav`
- 削除：`Assets/Resources/Audio/player/drop.wav`
- 変更：`Assets/_Scripts/Editor/SfxLevelsBuilder.cs`、`Resources/Audio/SfxLevels.asset`、README、CREDITS

### 重要な仕様
- 判定に使う速度・間隔は `CarryableObject` のインスペクター（Impact Min Speed / Impact Loud Speed / Impact Cooldown）
- 鉱石の重さは1〜5（`RoomiesMiningBuilder` の weights）なので、3段階すべてが使われる
- 音量の最終調整は `SfxLevels.asset` の `drop/light` `drop/medium` `drop/heavy`

### 確認状況
- Unityでのコンパイル：**確認済み**（エラー0）
- Console：**確認済み**（エラー0）
- 音量表：**確認済み**（3キーが `SfxLevels.asset` に入った）
- **Play Modeでの確認は未実施**：実際に投げて着地音が鳴るか、重さの違いが分かるかは未検証
- 落下音は距離26mまで届く設定。遠くの物音がうるさい場合は調整が要る

## 2026/10/22｜電車を「たまに通る」動きにした（音・車輪の回転つき）

### 今回の変更
- `BackdropTrain` を作り直し、**1回の通過ごとに間隔・速さ・向きを引き直す**ようにした
  - 間隔：近い線路は16〜41秒、遠い線路は24〜62秒のランダム
  - 速さ：指定値の0.8〜1.25倍をランダム（近い線路で約21〜33m/s）
  - 向き：毎回ランダムで逆走する。逆走時は車両ごと向きを変えて鼻先が進行方向を向く
- **車輪が転がるようにした**（進んだ距離から回転量を出す。逆走時は逆回り）
- **通過音**を追加（`train/pass`）。線路の中ほどに差しかかったときに、その位置から鳴る
  - 近い線路は音量0.7・遠い線路は0.35。届く距離は260m
- 走っていない間は描画を切るので、端に止まった電車が見えることはない

### 変更ファイル
- 変更：`Assets/_Scripts/Environment/BackdropTrain.cs`
- 変更：`Assets/_Scripts/Editor/RoomiesBackdropBuilder.cs`（新しい設定を割り当て）
- 変更：`Assets/_Scripts/Editor/SfxLevelsBuilder.cs`、`Resources/Audio/SfxLevels.asset`
- 新規：`Assets/Resources/Audio/train/pass.wav`（No.1111465「電車が鉄橋を通過」10.5秒）
- 変更：`Assets/_Scenes/GameRoom.unity`（置き直し・保存済み）、README、CREDITS

### 重要な仕様
- 動かすのは位置・回転・描画の切り替えだけ。実行時にオブジェクトは作らない
- 間隔や速さを変えたいときは `BackdropTrain` のインスペクター（Min/Max Wait、Min/Max Speed）
- 音量は `SfxLevels.asset` の `train/pass` でも調整できる

### 確認状況
- Unityでのコンパイル：**確認済み**（エラー0）
- Console：**確認済み**（エラー0）
- 設定値：**確認済み**（近い電車に 16〜41.6秒・20.8〜32.5m/s・両方向が入っている）
- **Play Modeでの走行・通過音・車輪の回転は未確認**（動きと音量の体感は未調整）

## 2026/10/22｜外側の街を不規則に作り直した（碁盤の目をやめた）

### 今回の変更
- 「左右対称・規則的すぎる・全部が交差点」という指摘への対応
  - **道**：通しの道は本道1本だけ。南北の枝道10本は位置も長さも幅もばらばらで、
    半分はT字で終わり、3割は行き止まりの広場。さらに斜めの旧道2本と、橋の架かった川を追加
  - **建物を4種類に**：
    - 家（切妻屋根＋煙突＋ドア＋窓）
    - ビル（階ごとの窓・屋上の設備・アンテナ）
    - 倉庫（シャッター・置いてある木箱）
    - 工場（高さの違う煙突2〜3本・丸タンク）
  - **かたまりで配置**：住宅地・商業地・倉庫街・工場地帯の7か所に分け、間に畑と林を置いた
  - **目印になる物**：電波塔（高さ80m）、観覧車、球形ガスタンク、丘の上の時計塔
  - 山も等間隔をやめて角度を±22度ばらし、距離は外側にだけばらす
    （内側へ寄せると街の中に山が生えてしまうため下限300mで固定）

### 変更ファイル
- 変更：`Assets/_Scripts/Editor/RoomiesBackdropBuilder.cs`
- 変更：`Assets/_Scenes/GameRoom.unity`（置き直し・保存済み）

### 重要な仕様
- 配置は固定の乱数種（20261022）で決めているので、作り直しても同じ街になる
- 走る電車以外はすべて静的（Batching/Occluder/Occludee Static）、影の投影なし、当たり判定なし
- 気に入らない部分はシーンビューで直接動かせる（作り直すと元に戻る）

### 確認状況
- Unityでのコンパイル：**確認済み**（エラー0）
- Console：**確認済み**（エラー0）
- 見た目：**確認済み**（俯瞰と街路の視点をキャプチャ。道が不規則に分かれ、
  建物の形と高さがばらけ、観覧車・電波塔・川が見えることを目視）
- オブジェクト数：**1707個**（前回925個から増えた。建物の作り込みを増やしたため）
- **Play Modeでのフレームレートは未測定**。重いようなら建物の数（`clusters` の count）を減らせる

## 2026/10/22｜遠景を作り直し：街を外へ延長・近くの高架・山を高ポリゴン化

### 今回の変更
- **マップの切れ目をなくした**（遊べる範囲は x±39.3 / z±24。その外に世界を続けた）
  - 900m四方の地面を敷き、道路を東西へ延長。交差する道も4本通した
  - 外側の街並み：建物約90棟（遠いほど高くして層を作る）＋街路樹60本
  - 柵の外にも街が続くので、「行けないけど先がある」見え方になった
- **家を出て左（-X側）のすぐ近くに高架**を通し、電車が頭上を走るようにした
  - 位置 x=-13、高さ12m。橋脚は道路の真上を避けて配置し、**橋脚だけ当たり判定あり**
  - 高欄・レール・枕木・橋脚（柱＋笠石＋基礎）まで作り込み
  - 電車は4両編成で107パーツ（窓・ドア・台車・車輪・前照灯・パンタグラフ）
- **山を高ポリゴン化**：24面×7段の円錐を尾根が出るように揺らしたメッシュを3種類生成。
  高い山には雪冠を付けた。3重の円で33個配置し、奥ほど青くして霞ませる
- 海側の遠い高架も残したが、遠くて見えない作り込みは省いた（26パーツ・枕木なし）

### 変更ファイル
- 変更：`Assets/_Scripts/Editor/RoomiesBackdropBuilder.cs`（作り直し）
- 新規：`Assets/_Prefabs/Backdrop/backdrop_mountain_{a,b,c}.asset`
- 削除：`Assets/_Prefabs/Backdrop/backdrop_mountain.asset`（10角錐の旧メッシュ）
- 変更：`Assets/_Scenes/GameRoom.unity`（`Roomies_Backdrop` を置き直し・保存済み）

### 重要な仕様
- 遠景は925オブジェクト。**走る電車以外はすべて静的（Batching/Occluder/Occludee Static）**にして、
  Unityがまとめて描けるようにした
- 当たり判定は近い高架の橋脚だけ。影の投影は全部オフ
- 近い高架の下は通れる（橋脚を避けて歩く）
- 作り直しは `Roomies/Environment/Build Distant Backdrop`（毎回まるごと置き直す）、
  外すのは `Remove Distant Backdrop`

### 確認状況
- Unityでのコンパイル：**確認済み**（エラー0）
- Console：**確認済み**（エラー0）
- 見た目：**確認済み**（家の前・街路・高架沿いの3方向をキャプチャし、
  地面の続き・高架・山なみ・雪冠を目視）
- オブジェクト数：**確認済み**（925個。簡略化前は1275個）
- **Play Modeでの確認は未実施**：電車の走行、橋脚の当たり判定、実際のフレームレート
- **海が見えなくなった**：地面を900m四方に広げたため、以前の「島＋海」の眺めは無くなった。
  海を残したい場合は地面の大きさを縮めるか、外周に水面を戻す必要がある

## 2026/10/22｜遠景に山なみと走る電車を追加（奥行きを戻した）

### 今回の変更
- 遠景が無く平坦に見えていたので、**山なみ**と**海上の高架を走る電車**を足した
  - 山：街の周りに3重の円で28個。手前は濃い緑、奥は青にして霞ませた（空気遠近）
  - 高架：2本（街の奥 z=-120 と、海側 x=170）。どちらから見ても電車が通る
  - 電車：先頭車＋客車3両。`BackdropTrain` が端から端へ走らせ、通り過ぎたら間を置いて次が来る
- 山のメッシュは10角錐を生成して資産化（`Assets/_Prefabs/Backdrop/backdrop_mountain.asset`）
- 既存の「遠景の家並み」（`Pocket gardens and distant silhouettes`）はそのまま

### 変更ファイル
- 新規：`Assets/_Scripts/Environment/BackdropTrain.cs`
- 新規：`Assets/_Scripts/Editor/RoomiesBackdropBuilder.cs`
  （`Roomies/Environment/Build Distant Backdrop` と `Remove Distant Backdrop`）
- 新規：`Assets/_Prefabs/Backdrop/backdrop_mountain.asset`
- 変更：`Assets/_Scenes/GameRoom.unity`（`Roomies_Backdrop` を配置・保存済み）

### 重要な仕様
- 遠景は**当たり判定なし・影の投影なし**。描画だけの飾りなので負荷はほぼ無い
- 電車は実体として置いてあり、実行時は位置を動かすだけ（AGENTS.mdの「実行時に作らない」に合わせた）
- 速さ・走る範囲・次の電車までの待ち時間は `BackdropTrain` のインスペクターで調整できる
- 山の数・距離・高さを変えたいときはツールを編集して置き直す（既存の遠景は毎回作り直す）
- 編集中は電車が端に止まって見える。動くのはPlay Mode中だけ

### 確認状況
- Unityでのコンパイル：**確認済み**（エラー0）
- Console：**確認済み**（エラー0）
- 見た目：**確認済み**（俯瞰と街の視点の両方をキャプチャし、山なみと高架が見えることを目視。山28個）
- **Play Modeでの電車の動き：未確認**（速度・間隔の体感は未調整）

## 2026/10/22｜指摘された10点の修正（足音・NPC・UI・音の被りなど）

### 今回の変更
1. **足音が重なってうるさい** → 足音専用の再生口を1本使い回す `GameAudio.PlayExclusive` を追加。
   次の足音が鳴るとき前の音を鳴らし直すので重ならない。最短間隔 `footstepMinInterval`（既定0.26秒）も追加
2. **足音の素材を差し替え** → 「ぽよぽよした子供の足音」から革靴の単発音2種へ。
   `player/footstep_1` `_2` の連番でランダムに鳴り分ける（旧 `footstep.wav` は削除）
3. **床の材質で足音を変える** → `Resources/Audio/FootstepSurfaces.asset`。
   足音のたびに足元へレイを1本飛ばし、当たったマテリアル名でピッチと音量を引く（木・芝・金属など13種）
4. **NPCの足音** → `NpcMotionFeedback` を警察・売人・運び屋のプレハブへ追加。位置から鳴る
5. **NPCがAポーズ** → 同じコンポーネントがモデルのAnimatorへ `Speed` を入れて歩かせる。
   プレハブのAnimatorにプレイヤーと同じ `Bob_animation.controller` を割り当てた
6. **物を落としたときの音** → `CarryableObject` が手を離したときに `player/drop` を全員へ
7. **スロット回転中の音** → 回っている間 `slot/reel` を鳴らす（重ならないよう同じ口を使い回す）
8. **朝の演出とBGMの被り** → `GameMusic` が朝の切替演出（`DayManager.IsTransitioning`）の
   終了を待ってから朝の曲を鳴らす。待ち時間はインスペクターで調整できる
9. **家具ショップのキーが分からない** → 夜に家の中にいる間だけ「[P] 家具ショップを開く」を常時表示。
   判定範囲 `houseBounds` はインスペクターで調整できる
10. **ポーズ画面が中央からずれている** → ポーズカードの位置を中央へ戻した（以前は -470 で左寄せ）。
    `Card Offset` で微調整できる

### 変更ファイル
- 新規：`Assets/_Scripts/Audio/FootstepAudio.cs`、`FootstepSurfaces.cs`、
  `Assets/_Scripts/Smuggling/NpcMotionFeedback.cs`
- 新規（ツール）：`FootstepSurfacesBuilder`、`NpcMotionSetup`
- 新規（音源）：`player/footstep_1.wav`、`player/footstep_2.wav`、`player/drop.wav`、`slot/reel.wav`
- 削除：`player/footstep.wav`（ぽよぽよした旧素材）
- 変更：`GameAudio`、`GameMusic`、`PlayerMovement`、`CarryableObject`、`SlotMachine`、
  `DayManager`（`IsTransitioning` 公開）、`FurnitureEditController`、`EscMenuUI`
- 変更：NPCプレハブ3体、`Resources/Audio/SfxLevels.asset`、README、CREDITS

### 重要な仕様
- 足音は「素材1つ＋ピッチと音量」で床の違いを出す。音源を増やさずに済ませる方針
- NPCのAnimatorは、コントローラーに**ある**パラメーターだけ触る（無い物を触ると警告が出るため）
- `Bob_animation.controller` には Speed / Blend / Emote 系しか無い。
  **ジャンプのアニメーションはコントローラー側に未実装**なので、NPCにも入っていない
- 家具ショップのキー案内は一時メッセージ表示中は出さない（`hintCoroutine` が走っている間は譲る）

### 確認状況
- Unityでのコンパイル：**確認済み**（エラー0）
- Console：**確認済み**（エラー0）
- 音源の長さ：**確認済み**（足音0.63/0.69秒、落下1.31秒、リール3.0秒）
- NPCプレハブ：**確認済み**（3体に `NpcMotionFeedback` とコントローラー割り当てが入った）
- **Play Modeでの確認は未実施**：足音の重なり具合、材質ごとの違い、NPCの歩き、
  スロットの回転音、朝のBGMの間、家具ショップの案内、ポーズ画面の位置はすべて未検証
- **ポーズ画面のずれは原因を断定できていない**（中央に戻しただけ）。直っていなければ画面の写真が要る

### 未完了・次の作業
- 上記をPlay Modeで確認し、音量（`SfxLevels.asset`）と材質の値（`FootstepSurfaces.asset`）を詰める
- NPCのジャンプ用アニメーションはコントローラーに追加が必要
- テスト失敗15件の切り分け（前回からの持ち越し）

## 2026/10/22｜閉鎖中の看板に「CLOSED」の紙を貼った

### 今回の変更
- 店名の看板（`ONE MORE ROCK`、`ONE MORE?`）に、閉店した店のように
  **紙をテープで貼った見た目**を足した（`Closed notice`：紙＋テープ2枚＋「CLOSED」の文字）
- 紙の大きさは看板の `TextMeshPro` の実寸から決めるので、看板を替えても追従する
- 看板そのものは消していない。`Roomies/Mining/Reopen Mine (remove gate)` で紙を剥がせば元に戻る

### 変更ファイル
- 変更：`Assets/_Scripts/Editor/MiningClosedGateBuilder.cs`
- 変更：`Assets/_Scenes/GameRoom.unity`（紙の実体を配置・保存済み）

### 確認状況
- Unityでのコンパイル：**確認済み**（エラー0）
- Console：**確認済み**（エラー0）
- 見た目：**確認済み**（シーンビューで2か所の看板に紙が貼られ、「CLOSED」が読めることを目視）
- 紙の大きさの好み（看板をどれだけ隠すか）は**未調整**。`AddPaperNotice` の倍率で変えられる

## 2026/10/22｜採掘入口から操作のヒントを消す・メニューにBGM・テストを初実行

### 今回の変更
- **閉鎖中の採掘場で「何ができる場所か」を見せないようにした**
  - 隠したもの：買取機 `mine_cashier`、`ORE BUYBACK` と `HOLD ORE + E` の看板、
    `E / DOWN`（E / CLOSED）の案内、昇降ボタン
  - 入口の小看板は `CLOSED` だけに変えた（`ONE MORE ROCK` の店名は残す）
  - `PlayerInteract` も閉鎖中は採掘関連の案内を一切出さない（Eのプロンプトも出ない）
  - 戻す用に メニュー `Roomies/Mining/Reopen Mine (remove gate)` を追加
    （シャッターを消し、隠した物と看板の文言を元に戻す）
- **メニューシーン（MainMenuSteam）にBGMを配置**して保存した
- **EditModeテストを初めて実行した**（これまで一度も実行されていなかった）

### 変更ファイル
- 変更：`Assets/_Scripts/Editor/MiningClosedGateBuilder.cs`（ヒントの隠し／戻し）
- 変更：`Assets/_Scripts/PlayerInteract.cs`（閉鎖中は採掘の案内と操作を出さない）
- 変更：`Assets/_Scenes/GameRoom.unity`（買取機などを非表示・看板の文言・保存済み）
- 変更：`Assets/_Scenes/MainMenuSteam.unity`（`GameMusic` を配置・保存済み）

### 重要な仕様
- `Transform.Find` は名前の中の `/` をパス区切りとして扱うため、
  「Sign - E  /  DOWN」のような名前は見つけられない。子を総当たりで比較している
- 隠した物は削除していない。アップデートで開放するときは Reopen メニューで戻せる

### 確認状況
- Unityでのコンパイル：**確認済み**（エラー0）
- 入口の見た目：**確認済み**（シーンビューのキャプチャで「ONE MORE ROCK / CLOSED」と
  シャッターだけになり、買取機・Eの案内が消えたことを目視）
- メニューシーンのBGM：**確認済み**（`GameMusic` が1つ・シーン保存済み）
- 新規テスト `RoomiesBalanceTests`：**5/5 成功**
- EditMode全体：**229/245 成功・15失敗・1スキップ**

### 未完了・次の作業：テストの失敗15件の切り分け
このリポジトリでテストを実行したのは今回が初めてで、**変更前の基準が無い**。
失敗が今回の変更によるものか、元から落ちていたのかは未判定。
- 採掘関連（6件）：`MiningSceneConfigurationPassesExistingValidation`、
  `MiningCannotSellLooseOreOrAnotherPlayersCargo`、`MiningClosureConfiscates...`、
  `MiningFailedDepositKeepsOreForRetry`、`MiningForcedDropReleases...`、`MiningSaleCredits...`
  → 採掘場を閉鎖した影響の可能性が高い
- 家賃関連（3件）：`RentCyclesContinueBeyondDayThree`、`RentSuccessAdvances...`、
  `RentFailurePreserves...` → 家賃を `GameBalance` 経由にした影響の可能性
- 配達・家具（5件）：`DeliveryCreatesInitialBoxesOnNetworkSpawn`、`FurniturePurchase...`2件、
  `MissingFurniturePrefabDoesNotCharge`、`UntaggedChildColliders...`
  → 今回触っていない範囲なので、元から落ちていた可能性が高い
- `UnitySkills.Tests.Core...` 1件はパッケージ側のテストで本件と無関係
- **次回：1件ずつ原因を確認し、仕様変更なら期待値を直し、不具合なら修正する**

## 2026/10/22｜夜の設備（冷蔵庫・ブレーカー）を追加して夜イベントとつないだ

### 今回の変更
- 夜イベントが「バナーが出るだけ」だったので、**触れる設備**を2つ足した
  - **冷蔵庫 `NightFridge`**：夜に E で食材を補充（既定¥300）。食費の夜イベントが来たとき
    在庫があれば請求を肩代わりして在庫が消える。夜イベント「冷蔵庫の故障」で壊れ、
    壊れている間は補充できない（修理は夜に E・既定¥400）
  - **ブレーカー `HouseBreaker`**：停電の夜だけ触れる。上げ直すと朝を待たずに明かりが戻る
- 共通の形 `HomeAppliance` を追加（今後の夜ギミックはこれを継ぐだけで足せる）
  - `PlayerInteract` への追加は1か所だけ（表示と実行の2分岐）
- 夜イベント側に2種類を追加：`BlackoutFixed`（復旧した）、`FoodBillCovered`（冷蔵庫で肩代わり）
- プレハブはAGENTS.mdの規約どおり：見た目は `Visual/Placeholder`、扉は `Pivot_Door/Visual`、
  レバーは `Pivot_Lever/Visual`、触る判定はルートのコライダー1つ、原点は足元・正面+Z

### 変更ファイル
- 新規：`Assets/_Scripts/Night/HomeAppliance.cs`、`NightFridge.cs`、`HouseBreaker.cs`
- 新規：`Assets/_Scripts/Editor/NightApplianceBuilder.cs`（`Roomies/Night/...`）
- 新規：`Assets/_Prefabs/Night/{NightFridge,HouseBreaker}.prefab`
- 変更：`Assets/_Scripts/Night/NightEventManager.cs`、`Assets/_Scripts/PlayerInteract.cs`
- 変更：`Assets/_Scenes/GameRoom.unity`（設備2つを配置・**未保存**）

### 重要な仕様
- 共有状態（在庫・故障・停電）はServerだけが変える。操作はRPC1往復で、距離もServerで確認する
- 金額・距離・扉の角度はすべて `[SerializeField]`。インスペクターで調整できる
- 設備が無いシーンでも夜イベントはこれまで通り動く（`Instance` が無ければ素通り）
- 置き場所は共用スペースの北側の壁ぎわ（冷蔵庫 21.8/3.3/22.9、ブレーカー 19.3/4.7/23.2）。
  **現物合わせは未調整**なので、シーンビューで動かして詰める想定

### 確認状況
- Unityでのコンパイル：**確認済み**（エラー0）
- Unity Console：**確認済み**（エラー0）
- プレハブ生成と配置：**確認済み**（2つとも1つずつシーンに存在）
- 見た目：**ざっくり確認**（室内のキャプチャで壁ぎわに置かれているのを確認。細かい位置は未調整）
- **Play Modeでの動作（補充・故障・停電復旧）：未実施**
- **シーンは未保存**

### 未完了・次の作業
- Unityで Ctrl+S（設備2つの配置）
- UnitySkillsのモードはまだ `auto` のまま。Bypassにすればテスト実行・シーン保存・
  メニューシーンへのBGM配置をこちらで行える
- ベッド（寝て夜を早送り）は未着手
- 残り：UIの実体化、ワールドの実行時生成の実体化、ミニバイト拡充

## 2026/10/22｜BGM導入・逮捕演出の映像化・音量と数値の集約・ゲームオーバー画面

### 今回の変更
- **BGMを導入した**（これまで音量スライダーだけで再生の仕組みが無かった）
  - Audiostockから3曲を取得（リポジトリを軽くするためMP3）。`Assets/_Audio/Music/` に配置
  - `GameMusic`（プレハブ）がシーンに常駐し、朝＝`day`、夜＝`night`、メニュー＝`menu` をクロスフェード
  - 音量は `GameSettings.BgmVolume`（設定画面のスライダー）がそのまま効く
  - ゲームオーバーでBGMを止め、`day/gameover` を鳴らす
- **逮捕演出を映像にした**（これまでIMGUIで青い四角と文字を出すだけだった）
  - 旧 `SmugglingArrestOverlay` を削除し、`ArrestCinematic`（プレハブ）に置き換え
  - 流れ：サイレン＋赤青フラッシュ → カメラが後ろ上へ引いて自分が映る → 白フラッシュ＋
    「ARRESTED」スタンプ（手錠SE）→ 暗転（サーバーのテレポート1.7秒に合わせる）→ 牢屋で明転
  - 追跡中の赤い脈動と警告文も同じ実体へ移した
  - 操作ロックを1.8秒→2.9秒にし、明転までカメラが戻らない間の誤操作を防いだ
- **効果音の音量をコードから外した**
  - `Resources/Audio/SfxLevels.asset`（31キー）に集約。インスペクターで調整する
  - 未配線だったSEを配線：ブラックジャック（配り始め・勝ち・負け）、家具（持ち上げ・設置）、
    家賃（成功・失敗）、起動ロゴ
  - 効果音を追加取得：`police/siren`、`police/arrest`、`day/gameover`
- **数値を `GameBalance.asset` に集約し、難易度上昇を入れた**
  - 家賃は周回ごとに上がる（既定：1周目500 → +150ずつ → 上限2000）
  - 夜イベントの金額倍率・「何も起きない夜」の重みの下がり方もここで調整する
  - `SmugglingConfig` の報酬・罰金・労働回数も同じ表から読むようにした
- **ゲームオーバー画面を作った**
  - `GameOverScreen`（プレハブ）。家賃がいくら払えなかったかを表示
  - ホストだけに「もう一度」（Day1の朝からやり直す。家具と所持金は残す）、全員に「メインメニューへ」
- **EditModeテストを6件追加**（`RoomiesBalanceTests`）：家賃の値上がりと上限、夜イベントの倍率と上限、
  平和な夜の重みの下限、音量表の未登録キーとマイナス値の扱い

### 変更ファイル
- 新規：`Assets/_Scripts/Audio/GameMusic.cs`、`Assets/_Scripts/Audio/SfxLevels.cs`、
  `Assets/_Scripts/GameBalance.cs`、`Assets/_Scripts/UI/GameOverScreen.cs`、
  `Assets/_Scripts/Smuggling/ArrestCinematic.cs`
- 新規（ツール）：`GameMusicBuilder`、`SfxLevelsBuilder`、`GameBalanceBuilder`、
  `GameOverScreenBuilder`、`ArrestCinematicBuilder`
- 新規（アセット）：`_Audio/Music/{menu,day,night}.mp3`、`Resources/Audio/police/{siren,arrest}.wav`、
  `Resources/Audio/day/gameover.wav`、`Resources/Audio/SfxLevels.asset`、
  `Resources/Balance/GameBalance.asset`、`_Prefabs/Audio/GameMusic.prefab`、
  `_Prefabs/UI/{ArrestCinematic,GameOverScreen}.prefab`
- 新規（テスト）：`Assets/Tests/Editor/RoomiesBalanceTests.cs`
- 削除：`Assets/_Scripts/Smuggling/SmugglingArrestOverlay.cs`
- 変更：`DayManager`、`NightEventManager`、`SmugglingPlayer`、`SmugglingConfig`、`GameAudio`、
  `PlayerMovement`、`SlotMachine`、`BlackjackTable`、`DeliveryButton`、`NetworkFurniture`、
  `LNStudioSplash`、`UITheme`、`HudThemer`、`Assets/Resources/Audio/README.md`、`Assets/_Audio/CREDITS.md`

### 重要な仕様
- 新しい物はすべて**シーン／プレハブの実体**。実行時に見た目を作らない（AGENTS.mdの新ルール）
- 曲の差し替えは `GameMusic` プレハブの3つのスロットを入れ替えるだけ
- 効果音の音量は `SfxLevels.asset`、ゲームの数値は `GameBalance.asset` に分けた
- `GameBalance.asset` が無くてもコード側の既定値で動く（壊れない）
- 家賃の値引き（大家の気まぐれ）は「その周の基本家賃の半額」までが下限

### 確認状況
- Unityでのコンパイル：**確認済み**（エラー0。テスト用アセンブリ込み）
- Unity Console：**確認済み**（エラー0）
- プレハブの参照割り当て：**確認済み**（`GameMusic` の3曲とAudioSource、`ArrestCinematic` の8要素）
- GameRoomへの配置：**確認済み**（`GameMusic`・`ArrestCinematic`・`GameOverScreen` が各1つ）
- `dotnet build`：**確認済み**（`Roomies.RegressionTests` もエラー0）
- **テストの実行：未実施**（`test_run_by_name` はUnitySkillsのautoモードで禁止）
- **Play Modeでの確認・音の試聴：未実施**（変わらず）
- **メニューシーンへのBGM配置：未実施**（`scene_load` がautoモードで禁止）
- **シーンは未保存**（`GameOverScreen` を置いた分）

### 未完了・次の作業
- Unityで Ctrl+S（`GameOverScreen` の配置）
- `MainMenuSteam` を開いて `Roomies/Audio/Place Music In Open Scene` を実行する
- UnitySkillsをBypassモードにすれば、シーンの保存・切り替え・テスト実行をこちらで行える
- 残り：UIの実体化（HUD→ロビー→ESC/設定）、ワールドの実行時生成の実体化、
  夜の中身（冷蔵庫・ブレーカー・ベッド）、ミニバイト拡充
- 効果音は未試聴のまま。`SfxLevels.asset` で音量調整が必要

## 2026/10/22｜「実行時に作らない」ルールを追加し、閉鎖シャッターを実体化

### 今回の変更
- `AGENTS.md` に **「実行時に作らない（エディタで全部触れる形にする）」** を追加した
  - 見た目・当たり判定・配置をスクリプトから新規生成しない。シーンかプレハブに実体を置く
  - 実行時のスクリプトは、置いてある物の表示切り替え・値の反映・アニメだけ行う
  - 数が実行時に決まる物（プレイヤー・鉱石・家具・配達物）だけ例外。その場合もプレハブを `Instantiate` する
  - 並べるのが大変な物はエディタ拡張（`Roomies/〜` メニュー）で生成してシーンに保存する
  - 数値は `[SerializeField]` にしてインスペクターから調整できるようにする
- 直前に入れた閉鎖シャッターが「Play Modeでしか出ない」作りだったので、ルールに合わせて作り直した
  - `MiningSite` の実行時生成（`BuildClosedGate` / `GatePart`）を削除
  - 代わりに `[SerializeField] closedGate` を追加し、`serviceClosed` に合わせて `SetActive` するだけにした
  - シーンへ置くツール `MiningClosedGateBuilder`（メニュー `Roomies/Mining/Build Closed Gate`）を追加
  - Unityでツールを実行し、`Mine entrance beside house/Closed gate` として実体を配置済み（シャッター1＋横板6＋警告帯2）

### 変更ファイル
- 変更：`AGENTS.md`
- 変更：`Assets/_Scripts/Mining/MiningSite.cs`
- 新規：`Assets/_Scripts/Editor/MiningClosedGateBuilder.cs`
- 変更：`PROGRESS.md`
- **未保存**：`Assets/_Scenes/GameRoom.unity`（`Closed gate` の実体と看板2枚の文言。Unityで Ctrl+S が必要）

### 重要な仕様
- シャッターはシーン上の実体なので、Play Modeに入らずに位置・大きさ・マテリアルを直せる
- `MiningSite.closedGate` に実体を割り当て済み。スクリプトは名前で探さない
- ツールは何度実行しても同じ結果（既にあれば作り直す）。アップデートで開放するときは
  `Closed gate` を消して `serviceClosed` をOFFにする
- 既定値はツール内の定数（幅3.4／高さ3.3／奥行0.16／z=-0.7）。シーン側で動かした分はツール再実行で戻る

### 確認状況
- C#コンパイル：確認済み（`dotnet build` の `Assembly-CSharp` / `Assembly-CSharp-Editor` ともエラー0、
  Unity側の再コンパイルもエラー0）
- ツールの実行：確認済み（`Closed gate` がシーンに生成され、`MiningSite.closedGate` へ参照が入った）
- **見た目：確認済み**（Play Modeに入らず、シーンビューのキャプチャでシャッター・横板・警告帯・
  「CLOSED FOR RENOVATION」「E / CLOSED」の表示を目視。確認用画像は削除済み）
- **シーンは未保存**。Ctrl+Sを押すまでディスクには反映されていない
- Play Mode・音の試聴・5人接続：未実施（変わらず）

### 未完了・次の作業：実行時生成が残っている箇所
新ルールの対象外（当面そのまま）だが、見つけたら実体化していく。
- **ワールドの見た目（優先度：高）**
  `BlackjackTable`（カード・チップ）、`CharacterCloset`（見た目プレビュー）、
  `SmugglingContact` / `SmugglingPlayer`（NPC周り）、`FurnitureEditController`（設置プレビュー）、
  `MiningFeedback`（破片・ガス）、`NetworkFurniture`（`Visual` 子）、`MiningPlayer`（ツルハシ）
- **UI（優先度：中・まとめて作業する前提）**
  `UITheme` / `HudThemer` / `MenuThemer` / `UIThemeBootstrap` / `EscMenuUI` /
  `MainMenuSettingsUI` / `EmoteWheelUI` / `LobbyUIManager` / `PlayerEarningListUI` /
  `DayResultUI` / `DayTransitionUI` / `RentPaymentUI` / `NightEventUI` / `LNStudioSplash` ほか
- **実体不要（見た目ではないので対象外）**
  `GameAudio` のAudioSourceプール、`SteamManager` の常駐オブジェクト、`NetworkDebugOverlay`

## 2026/10/22｜Unityで確認：コンパイル・採掘入口・音源の取り込み（Play Modeは未実施）

### 今回やったこと
- 起動済みのUnity（UnitySkills REST、port 8091）で、前の作業分を実機確認した
- `GameRoom.unity` を外部から書き換えたせいで「シーンが外部で変更された」ダイアログが出てエディタが停止していた。
  ユーザーが **Reload** を選択して解消（＝エディタ側の未保存のシーン編集は破棄された）
- シャッターが入口の看板（y=3.54）を隠す位置だったので、高さを 3.8→3.3、中心を 1.9→1.65 に下げた
- 入口の看板の文言を実機で変更（メモリ上のみ・**未保存**）
  - `MINING CO.  /  OPEN UNTIL SUNSET` → `CLOSED FOR RENOVATION`
  - `E  /  DOWN` → `E  /  CLOSED`

### 変更ファイル
- 変更：`Assets/_Scripts/Mining/MiningSite.cs`（シャッターの高さと警告帯の位置）
- 変更：`PROGRESS.md`
- 新規：`Assets/Resources/Audio/**/*.wav.meta` ほか（Unityが取り込み時に生成）
- **未保存**：`Assets/_Scenes/GameRoom.unity`（看板2枚の文言。エディタでCtrl+Sが必要）

### 確認状況
- Unityでのコンパイル：**確認済み**（2回とも `errorCount: 0`。警告1件は `EmoteWheelUI.cs` の既存の非推奨APIのみ）
- Unity Console：**確認済み**（リロード後のエラー0件）
- 採掘の閉鎖：**確認済み**（`MiningSite` の `IsServiceClosed=True` / `IsOpen=False` をエディタ上で読み出した）
- シャッターの座標：**確認済み（計算と実測の突き合わせ）**
  - 入口の実座標 (29,0,14)、`Roomies_Mining` ルートは原点、呼び出しボタンは (27.8,1.1,12.9)
  - シャッター面は z=13.22〜13.38 なので、ボタン（z=12.75〜13.05）は手前に残り押せる
  - 幅3.4は左右の支柱(x=27.35/30.65)の間に収まり、高さ3.3で開口部（y≈0〜3.3）をふさぐ
  - **ただしシャッター自体の見た目は未確認**（実行時生成なのでPlay Modeでしか出ない）
- 音源の取り込み：**確認済み**（9本すべて `AudioClip` として認識。`Resources/Audio/...` のパスも一致）
- 音の長さ・音量：**実測済み**（長さ1.2〜6.3秒。ただし新しい9本は既存の `money/*` よりRMSで約10dB大きい。
  `delivery/complete`・`night/lucky`・`slot/spin` はピークがほぼ0dBFS）
- **実際に音を聴いての確認：未実施**
- **Play Mode・5人接続・夜イベントの体感：未実施**（Play ModeはUnitySkillsのautoモードでは実行不可）
- スポーン地点：5か所あり、最小間隔1.4mで重なりなしを**確認済み**（出現の見た目は未確認）

### 未完了・次の作業
- Unityで **Ctrl+S** を押して看板2枚の文言を保存する（保存しないと元の「OPEN UNTIL SUNSET」に戻る）
- Play Modeでシャッターの見た目と、押したときの案内文を確認する
- 効果音9本を実際に鳴らして音量バランスを取る。大きすぎる場合は再生側の音量
  （`GameAudio.Play(key, volume)` の第2引数）を下げる
- 3D再生する音（`slot/*`）はステレオのままなので、必要なら Force To Mono を検討する
- 5人接続・夜イベントの体感調整は引き続き未着手

## 2026/10/22｜採掘を一旦閉鎖・5人対応・夜イベント拡充・効果音9本を追加

### 今回の変更
- **採掘場を閉鎖した**（リリース後のアップデートで開放する前提）
  - `MiningSite.serviceClosed`（既定ON）を追加。ONの間はエレベーター・ツルハシ・買取機・岩のどれも反応しない
  - 入口の建物はそのまま残し、昇降口にシャッターと警告帯をランタイム生成して「閉まっている」見た目にした
  - 呼び出しボタンは押せる位置に残し、押すと「採掘場はシャッターが降りている。アップデートで開放予定」と出る
- **5人プレイに対応した**
  - Steamロビーの上限を4→5に変更（コードの既定値と`MainMenuSteam`の設定値の両方）
  - ロビーの名札が画面幅に収まらないときだけ一列まとめて縮小する処理を追加。長すぎる名前は末尾を省略
- **夜イベントを拡充した**（6種→13種、良いことも起きるようにした）
  - 追加：空き巣／冷蔵庫の故障／隣人の騒音／宝くじ当選／大家の気まぐれ（家賃値引き）／落とし物／謎の小包（中身は半々）
  - Dayが進むほど金額が上がり（上限2.5倍）、「何も起きない夜」の確率が下がる
  - Day2以降はまれに2件同時に起きる。ただし出費イベントは同じ夜に重ならない
  - 直前の夜と同じイベントは出さない。Day1では家賃値上げを出さない
  - 冷蔵庫が壊れた次の食費は2倍。隣人の騒音があった翌朝は移動速度が0.85倍（夜になると戻る）
- **効果音を9本追加して配線した**（Audiostockから取得、Chrome経由）
  - 夜イベント3種（trouble/lucky/peace）、日付切替2種（morning/night）、スロット3種（spin/stop/win）、配達1種（complete）

### 変更ファイル
- 変更：`Assets/_Scripts/Mining/MiningSite.cs`（閉鎖フラグ・シャッター生成・閉鎖中の案内）
- 変更：`Assets/_Scripts/Network/SteamLobby.cs`、`Assets/_Scenes/MainMenuSteam.unity`（上限5人）
- 変更：`Assets/_Scripts/LobbyUIManager.cs`（名札のはみ出し対策）
- 変更：`Assets/_Scripts/Night/NightEventManager.cs`（イベント13種・日数スケール・2件抽選・寝不足）
- 変更：`Assets/_Scripts/DayManager.cs`（`CurrentDay`/`MaxDay`公開、家賃の値引き対応、朝夜の効果音）
- 変更：`Assets/_Scripts/PlayerMovement.cs`（`speedScale`：一時的な移動速度倍率）
- 変更：`Assets/_Scripts/SharedMoneyManager.cs`（`NightTrouble`/`NightLuck`の理由を追加）
- 変更：`Assets/_Scripts/Slot/SlotMachine.cs`、`Assets/_Scripts/Delivery/DeliveryButton.cs`（効果音の配線）
- 変更：`Assets/_Scenes/GameRoom.unity`（`MiningSite.serviceClosed: 1` を明示）
- 変更：`Assets/Resources/Audio/README.md`、`Assets/_Audio/CREDITS.md`
- 新規：`Assets/Resources/Audio/{night,day,slot,delivery}/`（WAV 9本）

### 重要な仕様
- 採掘の再開は `MiningSite.serviceClosed` をOFFにするだけ。シーンのオブジェクト・地下構造・鉱石プレハブは消していない
- 閉鎖中のシャッターは各クライアントがローカルに生成する見た目だけのもの。ネットワーク同期はしない
- 家賃は値引きもできるようになった（`ServerAddRentSurcharge`に負値）。ただし基本家賃の半額までが下限
- 寝不足の速度低下は各クライアントが自分のプレイヤーにだけ掛ける（RPCは増やしていない）
- 夜イベントのRPCは既存の`DayManager.ServerSendNightEvent`のまま。種類をbyteで足しただけなので通信量は変わらない
- 効果音は`Resources/Audio/`に置くだけで鳴る方式のまま。未入荷のキーは黙って無視される

### 影響範囲
- 採掘ジョブ全体（事実上プレイ不可になる）
- Steamロビー・参加人数・ロビーUI
- 夜の進行、共同口座、個人所持金、次回家賃、朝の移動速度
- スロット、配達、日付切替の音

### 確認状況
- C#コンパイル：確認済み（`dotnet build` で `Assembly-CSharp` / `Assembly-CSharp-Editor` / `Roomies.RegressionTests` の3つともエラー0。
  警告1件は `EmoteWheelUI.cs` の既存の非推奨API警告で今回とは無関係）
- 効果音9本のダウンロードとファイル配置：確認済み（WAV、長さ1.2〜6.3秒）
- Audiostockの作品番号・クレジット名：確認済み（ダウンロードモーダルの表示から取得）
- **Unity Editor／Play Modeでの確認：未実施**（UnityMCPが接続できずEditorを操作できなかった）
- **効果音は未試聴**。タイトルと用途タグで選んだだけで、音は聴いていない
- **閉鎖シャッターの見た目：未確認**。座標は`RoomiesMiningBuilder`の入口位置(29,0,14)から計算したもので、実際の位置合わせは未検証
- **5人での接続：未確認**。スポーン地点はシーンに5つあることだけ確認（配置の妥当性は未検証）
- **夜イベントの体感・金額バランス：未確認**

### 未完了・次の作業
- Unityを開いてコンパイルとConsoleを確認し、閉鎖シャッターの位置・見た目を目視で直す
- 採掘入口に「アップデートで開放予定」の看板テキストを出すか決める（今は音・バナーの文言のみ）
- 5人で接続し、スポーン5地点の重なり・ロビー名札・HUDの表示を確認する
- 夜イベントを一通り引いて、金額・2件同時・寝不足の体感を調整する
- 効果音9本を実際に鳴らし、長い／合わないものを差し替える（特に`day/morning`6.3秒、`night/peace`4.5秒）
- No.949044（17秒のファンファーレ）はダウンロード済みだが長すぎて不採用。`Downloads`に残っている
- ライセンス確認（Audiostock定額制エンタープライズの無料トライアル）の件は未解決のまま

## 2026/10/22｜家具の仮アセットを作り直した（無地の板 → 特徴のある形）

### 今回の変更
- 家具12種の仮アセットを、プリミティブ組み立て方式で作り直した
- 生成ツール `FurniturePlaceholderBuilder` を追加（メニュー `Roomies/Furniture/Rebuild Placeholder Art`）
- 調査ツール `FurnitureArtInspector` を追加（読み込み状況の確認と、一列に並べての目視確認）
- 既存パレット（`RoomiesArt/Materials` の13色）を流用し、新規マテリアルは作っていない

### 変更ファイル
- 新規：`Assets/_Scripts/Editor/FurniturePlaceholderBuilder.cs`
- 新規：`Assets/_Scripts/Editor/FurnitureArtInspector.cs`
- 変更：`Assets/Resources/RoomiesArt/Furniture/*.prefab`（12件すべて）
- 変更：`PROGRESS.md`

### 経緯：なぜ「箱」だったのか
- 旧アセットは頂点数が768〜11,089あり、数値だけ見ると造形されているように見えた
- しかし実際にレンダリングすると、面が細分化されているだけで**表面は完全に無地**だった
  （自販機はボタン・窓・取り出し口が一切ない赤い板）
- 頂点数を造形の指標にしたのが誤りで、目視確認で初めて判明した

### 重要な仕様
- 見た目はUnityプリミティブ（Cube/Sphere/Cylinder）を組み合わせて作る。メッシュアセットは生成しない
- **原点は中心のまま。**足元原点に変えると既存の設置位置計算が全部ずれるため、あえて規約の「足元原点」は適用していない
- 当たり判定はルートの `BoxCollider` ひとつだけ。飾りの子からはコライダーを削除している
- `BoxCollider` のサイズは `FurnitureCatalog` の `placeholderSize` と一致させる（12件とも一致を確認済み）
- 正面は +Z
- このプレハブ自体が「見た目」。`NetworkFurniture` が `Visual` という名前の子として生成するため、中に `Visual` を作らない（AGENTS.mdの家具の扱いに合わせた）
- 本アセットへ差し替えるときは `Assets/Resources/RoomiesArt/Furniture/<id>.prefab` を置き換えるだけでよい。カタログは `Resources.Load` で自動解決するのでコード変更は不要
- `FurnitureArtInspector` のレポートにある bounds 列はメッシュのローカル値なので、実寸の判断には使えない（実寸はルートの BoxCollider を見る）

### パーツ構成（主なもの）
- 自販機：本体・窓・ボタン3・缶9・取り出し口・看板（17パーツ）
- エナドリ冷蔵庫：本体・ガラス扉・取手・天板・棚3・缶9（16パーツ）
- ミラーボール：球体＋鏡タイル50枚＋吊り棒（52パーツ）
- ちょきんばこ：胴・鼻・コイン投入口・耳2・脚4（9パーツ）
- かべ掛け時計：枠・文字盤・長針・短針・軸・目盛4（9パーツ）

### 影響範囲
- 夜の家具ショップのプレビュー表示
- 設置済み家具の見た目
- 当たり判定のサイズは変わらないため、設置・持ち運び・効果判定への影響はない

### 確認状況
- C#コンパイル：確認済み（エラー0）
- 12件すべての `Resources.Load` 成功：確認済み（プレハブ無し0件）
- レンダラー数が1→3〜52へ増えたこと：確認済み
- `BoxCollider` のサイズがカタログ指定と一致：確認済み（12件すべて、不一致0）
- パーツ名の構成：確認済み（自販機・冷蔵庫・時計・ちょきんばこを目視）
- 作り直し前の見た目が無地の板だったこと：確認済み（シーンビューで撮影して確認）
- **作り直し後の見た目：未確認**（シーンビューカメラの構図合わせがうまくいかず、全12件を並べた画で確認できていない）
- Unity Playでの表示：未確認
- GameRoomシーン：変更なし（一時配置したプレビューは削除済み、ファイル差分0件）

### 未完了・次の作業
- Unityで `Roomies/Furniture/Preview Row (place in scene)` を実行し、12件の見た目を目視で確認する（確認後は `Preview Row (clear)` で消す）
- 形が分かりにくい家具があれば `FurniturePlaceholderBuilder` の該当メソッドを調整して再生成する
- 旧アセットが参照していた `Assets/Resources/RoomiesArt/Meshes/*.asset` のうち、家具12件ぶんが未使用になった。他が参照していないか確認してから整理する
- 本アセットが用意できたら `Furniture/<id>.prefab` を置き換える

## 2026/10/21｜効果音を本番音源で導入・足音/UI/お金へ配線

### 今回の変更
- 採用が決まった効果音7本を本番WAVで取得し`Resources/Audio/`へ配置
- 足音・ジャンプ・着地・UI決定・UIキャンセル・入金・出金に実音を配線
- 足音を距離積算式で鳴らす処理を追加（速く動くほど間隔が詰まる）
- しゃがみ移動は歩幅を1.4倍・音量を約半分にして忍び足にした
- ジャンプ音を既存の`PlayJumpRpc`へ相乗りさせ、全クライアントで鳴るようにした
- 着地音用に`PlayLandRpc`を追加（ジャンプ1回につき1度なので低頻度）
- `UIButtonJuice`の押下時にUI音を鳴らす処理を追加
- ボタン名とラベルから「戻る・閉じる系」を推定し、キャンセル音へ自動で振り分けるようにした
- 共同口座の増減（`SharedMoneyManager.SharedMoneyChanged`）へ入金・出金音を配線
- クレジット表記用に`Assets/_Audio/CREDITS.md`を追加

### 変更ファイル
- 新規：`Assets/Resources/Audio/player/footstep.wav`（No.805951）
- 新規：`Assets/Resources/Audio/player/jump.wav`（No.69491）
- 新規：`Assets/Resources/Audio/player/land.wav`（No.52495）
- 新規：`Assets/Resources/Audio/ui/confirm.wav`（No.146290）
- 新規：`Assets/Resources/Audio/ui/cancel.wav`（No.139690）
- 新規：`Assets/Resources/Audio/money/gain.wav`（No.134475）
- 新規：`Assets/Resources/Audio/money/spend.wav`（No.1014552）
- 新規：`Assets/_Audio/CREDITS.md`
- 変更：`Assets/_Scripts/PlayerMovement.cs`
- 変更：`Assets/_Scripts/UI/UITheme.cs`
- 変更：`Assets/_Scripts/UI/HudThemer.cs`
- 変更：`Assets/Resources/Audio/README.md`
- 変更：`PROGRESS.md`

### 重要な仕様
- 音源はAudiostockの定額制エンタープライズプランで取得した本番WAV（48kHz/24bit中心）。試聴用サンプルMP3は使っていない
- 足音は`PlayerMovement.footstepDistance`（既定1.55m）だけ水平移動するごとに1回鳴る。Inspectorから調整できる
- **足音は自分のぶんだけローカルで鳴る。** 高頻度でRPCを打たないため（AGENTS.mdの「不正対策だけを目的とした高頻度RPCは避ける」と同じ理由で通信量を抑えた）
- ジャンプ・着地はRPC経由なので他プレイヤーのぶんも聞こえる
- UI音は押した瞬間（`OnPointerDown`）に鳴らす。離した時より反応が良く感じるため
- キャンセル音の振り分けは`UIButtonJuice.CancelNameHints`による名前・ラベルの推定。外した場合は生成側で`useCancelSound`を立てる
- 足音は1本のみ採用のため、`GameAudio`のピッチ揺らぎ（±9%）で単調さを散らしている。増やす場合は`footstep_1`〜`_8`へ改名して並べればコード変更なしで鳴り分ける
- 音源の差し替えは`Resources/Audio/`のファイルを置き換えるだけでよい。Inspector配線は無い

### 影響範囲
- プレイヤーの移動・ジャンプ・着地
- `UIButtonJuice`が付く全ボタン（メインメニュー・ESC・ロビー・設定・クローゼット等）
- 共同口座の増減表示
- マルチプレイ（ジャンプ・着地のRPCが各1種増える）

### 確認状況
- C#コンパイル：確認済み（エラー0、警告1件は`EmoteWheelUI.cs`の既存の非推奨API警告で今回とは無関係）
- Unity Console：確認済み（エラー0件）
- WAV7本のインポート：確認済み（`.meta`生成済み）
- `AudioClip`として認識されていること：確認済み（footstep/jump/confirm/gainをUnity側で型確認）
- `Resources.Load`のパス整合：コード上で確認済み（`Audio/` ＋ キー）
- Audiostockのクレジット名：確認済み（ダウンロード履歴から取得）
- **Unity Playでの実際の発音：未確認**（Play Mode開始はUnity Skillsの権限区分で現在のautoモードから実行できないため）
- 音量バランス：未調整（コード上の初期値のまま）
- Host/Client間でのジャンプ・着地音:未確認
- しゃがみ忍び足の体感：未確認

### 未完了・次の作業
- Unity Playで7音すべてが鳴ることと、音量バランスを確認する
- 足音の歩幅（`footstepDistance`）とUI音の音量を実プレイで調整する
- キャンセル音の名前推定が外しているボタンを洗い出し、`useCancelSound`を直接立てる
- 他プレイヤーの足音をどう鳴らすか決める（NetworkAnimator経由かローカル位置差分か。RPCは使わない方針）
- 第2段階：採掘4音（`mining/hit` `break` `sale` `warning`）の候補選定と差し替え。現在の`Assets/_Audio/Mining/`はコード生成のサイン波プレースホルダ
- 未配線の箇所：スロット・ブラックジャック・配達・家具・日付切替・家賃・夜イベント・密輸/警察・エモート・起動ロゴ
- **ライセンス確認：**定額制エンタープライズプランは現在**無料トライアル**（2026/10/01〜2027/03/31）。Steam配布への同梱と契約終了後の継続利用が認められるか担当営業に確認する
- ライセンス証明書の発行（マイページ > 購入者情報 の設定が必要）

## 2026/10/21｜既存プレハブを「見た目は Visual の下」の形にそろえた

### 今回の変更
- 見た目を `Visual` の下にまとめ、ロジック・通信・判定はその外に残した（オブジェクトは移動と名前変更だけ、参照は維持）
  - CharacterCloset：`Appearance_REPLACE_ME` → `Visual`
  - Slot：`Model` → `Visual`（画面の `Canvas` は外のまま）
  - BlackjackTable：テーブル・レール・脚・プレートを新しい `Visual` の下へ
  - DeliveryBox：`NormalVisual`／`RareVisual` → `Visual/Normal`／`Visual/Rare`
  - MiningOre_0〜10：鉱石モデルを `Visual` の下へ
  - Dealer／Giver／Police／PaperBag：`VisualRoot` → `Visual`
  - JailLabor：仮の見た目を `Visual/Placeholder` へ
- 名前で探していたエディタ用ツールを新しい名前に対応（旧名でも動く）
- CharacterCloset を実行時に作る場合も、見た目を `Visual` の下に作るようにした
- `AGENTS.md`：「ぶつかるだけ」のコライダーは `Visual` の中に置いてよいと明記

### 変更ファイル
- 新規：`Assets/_Scripts/Editor/RoomiesPrefabConventionFixer.cs`
- 変更：上記プレハブ17個
- 変更：`Assets/_Scripts/CharacterCloset.cs`
- 変更：`Assets/_Scripts/Editor/RoomiesExistingArtFinisher.cs`
- 変更：`Assets/_Scripts/Editor/RoomiesPlayabilityPolish.cs`
- 変更：`Assets/_Scripts/Smuggling/Editor/SmugglingPrefabGenerator.cs`
- 変更：`AGENTS.md`、`PROGRESS.md`

### 確認
- 確認済み：コンパイルエラーなし。コンソールにエラーなし。GameRoom に置かれた各プレハブ（スロット3台、NPC、ブラックジャック、クローゼット）が新しい形で読み込まれている。
- 確認済み：プレハブの差分は名前・親子関係の変更と `Visual` の追加だけ（消えたオブジェクトはない）。
- 未確認：自動テスト（Unity側のツールの安全モードで実行不可）。プレイでの動作確認。

## 2026/10/21｜プレハブのルールを決定（見た目の差し替え前提）

### 今回の変更
- `AGENTS.md` に「プレハブと仮アセット」の決まりを追加（コード・プレハブ・シーンは変更なし）
  - 背景・環境は直接置いて丸ごと置き換えてよい
  - ギミック付きはプレハブにし、見た目は子の `Visual` の下だけに置く
  - ギミックが使う位置は `Visual` の外の `Anchor_` オブジェクトにする
  - ドアが開く冷蔵庫などもギミック付きに含める。動く部品は軸 `Pivot_〇〇` をルート直下に置き、見た目は `Pivot_〇〇/Visual` に入れる

### 変更ファイル
- 変更：`AGENTS.md`
- 変更：`PROGRESS.md`

### 未対応
- 既存プレハブは旧名のまま：`Appearance_REPLACE_ME`、`Model`、`ModelRoot`、`NormalVisual`／`RareVisual`
- BlackjackTable は見た目の部品がルート直下にあり、差し替えられる形になっていない

## 2026/10/21｜効果音の再生基盤を追加・Audiostockから候補選定

### 今回の変更
- 効果音の再生口 `GameAudio` を新規追加
- `Resources/Audio/` 以下へファイルを置くだけで鳴る方式にした（Inspector配線なし）
- 連番ファイル（`key_1`〜`key_8`）をランダムに鳴り分ける仕組みを追加
- `GameSettings` へ効果音音量 `SfxVolume` とBGM音量 `BgmVolume` を追加
- 音声ファイルの置き場とファイル名規則を `Assets/Resources/Audio/README.md` に記載
- Audiostockで第1段階ぶんの効果音候補を選定（未DL・未採用）

### 変更ファイル
- 新規：`Assets/_Scripts/Audio/GameAudio.cs`
- 新規：`Assets/Resources/Audio/README.md`
- 新規：`Assets/Resources/Audio/{player,ui,money,mining}/`（空フォルダ）
- 変更：`Assets/_Scripts/UI/GameSettings.cs`
- 変更：`PROGRESS.md`

### 重要な仕様
- 効果音は `GameAudio.Play("ui/confirm")` / `GameAudio.PlayAt("player/land", pos)` で鳴らす
- キーは `Assets/Resources/Audio/` からの相対パス。**Inspector配線は不要**
- 連番は1から詰めて置く。`key_3` が欠けると `key_4` 以降は読まれない
- **クリップが未入荷のキーは黙って無視する。**音が無くてもゲームは壊れない
- AudioMixerは使わない。Masterは既存の `AudioListener.volume`、効果音は `GameSettings.SfxVolume` を再生側で掛ける（AGENTS.mdの「軽さ・分かりやすさ優先」に合わせた）
- AudioSourceは12個を使い回す。1音ごとにGameObjectを作らない
- `Assets/_Audio/Mining/` の既存4ファイルは `RoomiesMiningBuilder.Tone()` が生成したサイン波＋ノイズのプレースホルダ。第2段階で差し替える

### 影響範囲
- 効果音の再生基盤（新規。既存挙動への影響なし）
- `GameSettings`（音量項目の追加のみ。既存の Master 音量の挙動は変更していない）
- まだどの呼び出し元にもフックしていないため、ゲームの見た目・音は現状変わらない

### 確認状況
- **C#コンパイル：未確認**（Unity自体は起動中。Unity MCPが `Connection revoked` で未承認、かつUnitySkills RESTサーバーが未起動のため接続できない）
- Audiostockの契約確認：確認済み（定額制エンタープライズプラン・無料トライアル、2026/10/01〜2027/03/31、`tk230088` でログイン）
- 定額制なのでダウンロードに追加課金が無いこと：確認済み（購入作品0件）
- 候補の作品番号・尺・作者：確認済み（検索結果から取得）
- 音声ファイルのダウンロード：**未実施**
- 各候補の実際の音：**未試聴**（私は音を聞けないため、採用判断はユーザー側）
- 呼び出し元へのフック：未実施

### 未完了・次の作業
- 候補を試聴して採用を決める（ユーザー）
- 採用分をDLし `Resources/Audio/` 配下へ規則どおりの名前で配置する
- 呼び出し元へフックする：`PlayerMovement`（足音・ジャンプ・着地）、`UIButtonJuice`／`EscMenuUI`（決定・キャンセル）、`SharedMoneyManager.SharedMoneyChanged`（入金・出金）
- 第2段階として採掘4音を差し替え、`MiningSite` の `AudioClip` 参照を `GameAudio` 経由へ寄せるか検討
- Unity側で接続を復帰させてからコンパイル確認とPlayでの音量バランス調整
  - Unity MCP：`Project Settings > AI > Unity MCP` で接続を承認する
  - UnitySkills REST：`Window > UnitySkills` でサーバーを起動する（自動起動の設定も可）
- **ライセンス確認：**定額制プランの利用規約で、Steam配布のゲームへの同梱と、契約終了後の継続利用が認められるかを確認する（無料トライアル中の取得ぶんの扱いも）

## 2026/09/24｜main・採掘・アニメーションの統合

### 今回の変更
- main（523d7be）、codex/astra-debug-20260905（b0d4b00）、feat/add-animation-test（cfb5f2d）を統合。
- 採掘・街並み・家具/日付処理とHumanoid/エモート/ジャンプを併存。
- 非OwnerにもAnimatorを初期化し、未定義IsSprintingパラメーターの書き込みを削除。
- メニュー/操作ロック/Despawn時のエモートホイールを閉じ、歩行中からしゃがみに遷移できるよう補修。
- シーン/Prefab/採掘構成とアニメーション統合部分のEditorテストを追加。

### 確認状況
- Gitのブランチ統合と静的参照検査：実施。対象のGUID重複・ローカル参照切れなし。
- Unityバッチ検証：開始後、ユーザーが実機確認を担当する指示により中止。コンパイル/テスト/Host・Client動作の完了は未確認。
- 既存のリモート歩行・しゃがみアニメーション同期の制限は今回の統合では変更しない。

### 作業保全
- 元の未コミット変更は別途バックアップし、統合後も未コミット状態で保持する。
- 復元用ブランチ：backup/pre-merge-20260924。

## 2026/09/06｜地下採掘を既存ジョブ・運搬・経済へ統合

- 既存Progress/TODO、操作・運搬・重量・資金・Day・Scene/Prefab・NGO構成を確認して着手。
- 家の東に入口と買取機、GameRoom内に地下3層・左右採掘室・階層リフト・線路と留置トロッコを配置。既存の家→牢屋→配送区画を保持。
- ツルハシ、18鉱脈、鉱石/ガラクタ11種、現物ドロップ、既存F運搬/投げる/重量、地上帰還、共同口座への売却を実装。
- 昼の残り時間を閉鎖時計に使用。日没時の手持ち鉱石没収と帰還、翌朝の鉱脈復旧、深層の停電/ガス/落盤を追加。
- 巨大金鉱・鑑定価格の壺・レア演出、既存HUD内の時間/重量/価格/売却通知を追加。
- 岩HP・生成・換金・イベントはサーバーで確定。既存DefaultNetworkPrefabsへ登録。運搬の同時保持と投げた直後の別人取得時のCollider復元も補強。
- コンパイルとEditorの参照/物理検査を実施。採掘の回帰テスト5件を追加。実行テスト・Host/Client通しプレイはUnitySkillsのAllowlist待ちで未検証。
- 走行トロッコ、爆薬、ツルハシ強化、2人運搬は未実装。詳細・操作・価格・検証の区別は `ROOMIES_MINING_2026-09-06.md`。

## 2026/09/05｜スロット距離判定・UI・牢屋の配置修正

- スロットのネットワーク親原点が筐体から約4940m離れていたため、ServerのBET距離判定を筐体Colliderへの最短距離に変更。Prefabで参照を明示し、見た目とCollider寸法も整合。
- スロット盤面を角丸の3リール、BET、結果、操作案内で構成し直し、筐体前面へ配置。再テーマ適用時にリールが背景に隠れない描画順へ修正。
- HUDを左上の時間、右上の共同口座・家賃進捗、左下の現在目標に整理。共通UIを落ち着いた青緑系へ変更。時計の折り返し・口座ラベルの重なりを解消。
- 家の隣に格子・屋根・寝台・作業台つきの牢屋を建設。JailPointを内部へ配置し既存の逮捕・労働・釈放処理へ接続。
- DeliveryZoneはx=-3.8へ移し、ボタン・看板・区画線・干渉する植栽も移動。「家→牢屋→デリバリー」の配置に分離。
- Unityコンパイル: エラー0、警告0。スロット3台の近距離許可・遠距離/NaN拒否、牢屋と納品判定の分離、牢屋出現位置のCapsule重なりなしを検査済み。実Play ModeのBET・逮捕から釈放までの通し操作は未検証。
- 再適用: `Roomies/Polish/Repair Slot and Build Jail`。HUDのEditor確認画像は `Roomies/Polish/Render HUD Review`。保存画像と検査結果は `ArtReview/2026-09-05/`。

## 2026/09/05｜背景・家具・NPC外観の制作

- GameRoomに家の内装・屋根・階段、店舗外観、街路、植栽、遠景を配置。背景は `RoomiesNeighborhood.prefab` として保存。
- 購入家具12種と小物・設備17種をメッシュPrefab化し、購入カタログへ接続。既存NPC3種はBobモデルを再利用し、スロット外装も置換。
- 朝夜に連動する太陽光を追加し、家の出現位置を5地点に調整。
- Unityコンパイル: エラー0・警告0。家具12種、実際のCharacterController寸法による出現位置5地点、NPC3種のアセット検査に合格。背景のMissing Script 0。
- Play Mode・マルチPC・性能検証は未実施。制作範囲・再生成方法・未検証事項は `ROOMIES_ART_2026-09-05.md`、確認画像は `ArtReview/2026-09-05/`。

## 2026/09/05｜Astra デバッグ：開始・購入・配送の安定化

### 今回の変更
- Progress／TODO／各セットアップと現在の実装・Scene・Prefab設定を照合。詳細は `ROOMIES_REVIEW_2026-09-05.md`。
- ロビー開始の多重起動、開始待ち中の退出、退出後の遅延入室、開始済みロビー参加、Host離脱処理を修正。
- NGOのShutdown完了を待ってメニューへ戻すよう変更。開始・失敗メッセージと開始ボタンのBusy判定を修正。
- 家具購入をServerで検証し、商品indexだけをClientから受信。配達地点と全注文共通の配置順をServerで決定。
- 家具は生成成功後だけ決済。朝・夜終了演出中・Game Over・不正Prefab等では引き落とさない。
- DayManagerのネットワーク購読と初期状態反映を修正。遷移中フラグを同期。
- 配送箱の初期生成をOnNetworkSpawnへ移し、Untaggedの子Colliderと複数Colliderの出入りを修正。
- Serverロジックの回帰テスト8件を追加。家具TODOの古い状態を明示し、現行手順を更新。

### 確認状況
- Unityコンパイル：確認済み（エラー0・警告0）。
- Unity Test Runnerの検出：追加した8件すべてRunnableを確認（実行成功とは別）。
- `_Scenes`／`_Prefabs` の直接のMonoScript GUID参照：未解決0件。
- 回帰テスト実行：未確認。UnitySkills Autoモードの `MODE_FORBIDDEN` により、`test_run_by_name` のAllowlist登録待ち。
- Steam Host/Client実機・通しプレイ・見た目：今回未確認。
- ブランチ：`codex/astra-debug-20260905`。コミット／pushは未実施。

### 次の作業
- 回帰テスト → 2アカウントで接続・同時購入・切断・家賃成功／失敗を確認。
- 1〜5人仕様に対し現SceneのSteamロビー上限は4人。上限と5人時のスポーン／UIを確認する。
- 仮家具の本番化、Game Over導線、食費と共同資金、難易度上昇を既存システムで仕上げる。

## 2026/08/07｜1回目

### 今回の変更
- しゃがみキーを離した際、立ち姿勢ぶんのカプセル空間が空いているか確認する処理を追加
- 天井・家具・階段裏などで立ち上がれない間は、移動速度・カメラ・アニメーションを含めてしゃがみ状態を維持
- 頭上判定は立ち上がり要求中だけ実行し、`OverlapCapsuleNonAlloc` と再利用バッファでGC負荷を回避
- 自分自身と子オブジェクトのCollider、Triggerを判定対象から除外

### 変更ファイル
- 変更：`Assets/_Scripts/PlayerMovement.cs`
- 変更：`PROGRESS.md`

### 重要な仕様
- 現在のCharacterController下端を固定した仮の立ち姿勢カプセルで空間を確認する
- 判定カプセルは`skinWidth`ぶん内側へ縮め、床との接触を天井障害として誤検出しない
- 立ち上がり途中に空間が塞がった場合も、次フレームからしゃがみ姿勢へ戻す
- 判定対象レイヤーは`stanceCollisionMask`で調整可能（初期値は全レイヤー）

### 確認状況
- 変更差分：確認済み
- `Assembly-CSharp.csproj`代替コンパイル：成功（警告0・エラー0）
- Unity MCP経由のConsole確認：未確認（現在のCodexセッションにUnity MCPツールが公開されていないため）
- 低い天井・家具の下での実プレイ確認：未確認

### 未完了・次の作業
- Unity上で低い天井の下からしゃがみキーを離し、姿勢が維持されることを確認
- 頭上空間が空いた直後に自然に立ち上がることを確認
- Host/Clientそれぞれで姿勢・移動速度・アニメーション表示を確認

## 2026/08/05｜1回目

### 今回の変更
- 警察の追跡中に、対象プレイヤーだけへ赤い画面端の脈動を表示
- 画面上部へ「警察に追われている！」と逃走案内を常時表示
- 複数警察の追跡状態をServer側で軽量に管理し、全員から逃げ切るまで表示を維持
- 逃走成功、紙袋消失、朝、逮捕、警察消滅時に追跡表示を自動解除

### 変更ファイル
- 変更：`Assets/_Scripts/Smuggling/SmugglingPolicePatrol.cs`
- 変更：`Assets/_Scripts/Smuggling/SmugglingPlayer.cs`
- 変更：`Assets/_Scripts/Smuggling/SmugglingArrestOverlay.cs`
- 変更：`Assets/_Scripts/Smuggling/SETUP.md`
- 変更：`PROGRESS.md`

### 重要な仕様
- 追跡表示は対象プレイヤーのOwnerだけに表示する
- 追跡開始・終了時だけRPCを送り、毎フレーム通信しない
- 既存の発見バナー、逃走成功バナー、逮捕演出は維持する
- 追加のPhysics判定、全体検索、Scene配置、Prefab登録は不要

### 影響範囲
- 闇バイトの警察AI
- 追跡中HUD
- 逮捕・逃走演出
- Host/ClientのOwner向け表示同期

### 確認状況
- 変更差分：確認済み
- コンパイル：確認済み（変更3スクリプトすべてエラー0）
- Console：確認済み（エラー0・警告0）
- Host動作：未確認
- Client動作：未確認

### 未完了・次の作業
- Host/Clientで追跡開始・逃走・逮捕時の表示切り替えを実プレイ確認
- 実解像度で上部表示のサイズと視認性を確認

## 2026/08/03｜5回目

### 今回の変更
- Roomiesのマルチプレイがフレンド招待中心であることをAI開発ルールへ明記
- 重いアンチチートより軽さ・反応・遊びやすさを優先する方針を追加
- 維持する基本検証と、避ける過剰検証の境界を明文化

### 変更ファイル
- 新規：`AGENTS.md`
- 変更：`PROGRESS.md`

### 重要な仕様
- 野良プレイヤーとの公開マッチングは現時点で想定しない
- 低負荷なNull・範囲・所有者確認と、共有状態のServer権限は維持する
- 高頻度RPC、毎フレーム距離検証、重複Physics判定、過剰ログは避ける
- 通常プレイに影響しない悪意ある操作だけの対策は過剰実装しない

### 影響範囲
- 今後のマルチプレイ実装
- Server検証
- グリッチ対策
- 通信量と実行時パフォーマンス
- AIによるコードレビューと実装判断

### 確認状況
- ルール記載：確認済み
- 既存コード変更：なし
- コンパイル：対象外
- Host/Client動作：対象外

### 未完了・次の作業
- 今後の機能追加時に本ルールへ沿って検証コストを判断する

## 2026/08/03｜4回目

### 今回の変更
- スロットのServer側距離拒否を削除し、通常操作でBETが誤拒否される問題を修正
- デバッグ用Nキーのターン送りを通常ビルドでも一時的に再有効化
- Nキー機能を初期状態で有効化

### 変更ファイル
- 変更：`Assets/_Scripts/Slot/SlotMachine.cs`
- 変更：`Assets/_Scripts/DayManager.cs`
- 変更：`PROGRESS.md`

### 重要な仕様
- スロットは距離では拒否しない
- スロットのPlayer所有者検証、BET値検証、共同口座の支払い判定は維持する
- Nキーのターン送りはHostのみ実行できる
- Nキー機能は製品版確定前に無効化または削除する

### 影響範囲
- スロット
- 朝夜ターン進行
- Hostデバッグ操作
- マルチプレイのServer検証

### 確認状況
- 変更差分：確認済み
- コンパイル：確認済み（`SlotMachine.cs`・`DayManager.cs`ともエラー0）
- Console：確認済み（エラー0・警告0）
- `pCube4`警告：Domain Reload後も再発なし
- Host動作：修正後未確認
- Client動作：修正後未確認

### 未完了・次の作業
- HostでスロットBETとNキーを実プレイ確認
- ClientからスロットBETできることを確認
- 製品版前にNキーデバッグ機能を削除

## 2026/08/03｜3回目

### 今回の変更
- `pCube4`の巨大三角形警告が無効化後もScene読み込み時に出る問題を根本修正
- メインメニュー背景専用`pCube4`から不要なMeshColliderを削除

### 変更ファイル
- 変更：`Assets/_Scenes/MainMenuSteam.unity`
- 変更：`PROGRESS.md`

### 重要な仕様
- `pCube4`のMeshRenderer、MeshFilter、Transform、Groundタグは維持する
- MainMenuSteamにはRigidbodyと`pCube4`を参照するスクリプトがなく、物理判定は使用しない
- GameRoomの地面・Colliderには変更を加えない

### 影響範囲
- メインメニュー背景Sceneの読み込み
- Unity EditorのConsole警告

### 確認状況
- 修正対象Sceneの未ロード・未Dirty状態：確認済み
- Scene YAML参照整合性：確認済み
- MainMenuSteam再インポート：確認済み
- コンパイル：確認済み（エラー0）
- Console：確認済み（エラー0・警告0）
- `pCube4`警告：再発なし

### 未完了・次の作業
- 実ゲーム起動時のMainMenuSteam表示を最終確認

## 2026/08/03｜2回目

### 今回の変更
- メインメニュー背景の巨大三角形MeshCollider警告を解消
- メインメニューの未収録文字「▶」を外し、TMPの文字欠け警告を解消
- Player Prefab内の重複した`PlayerNameDisplay`を削除し、Netcodeスポーン警告を解消

### 変更ファイル
- 変更：`Assets/_Scenes/MainMenuSteam.unity`
- 変更：`Assets/_Scripts/UI/MenuThemer.cs`
- 変更：`Assets/_Prefabs/Player.prefab`
- 変更：`PROGRESS.md`

### 重要な仕様
- 名前表示Canvasは非表示のまま維持する
- プレイヤー名とBobBody色の同期を担当するルート側`PlayerNameDisplay`は維持する
- `pCube4`はメインメニュー背景の表示を維持し、不要なMeshColliderのみ無効化する

### 影響範囲
- メインメニュー背景
- メインメニューのPLAYボタン
- プレイヤー名・キャラクター色のマルチプレイ同期

### 確認状況
- 修正前Host動作：ユーザー確認済み
- 変更差分：確認済み
- コンパイル：確認済み（エラー0）
- Console：確認済み（エラー0・警告0）
- Missing Script：確認済み（Scene・Prefabとも0件）
- Host動作：修正後未確認
- Client動作：修正後未確認

### 未完了・次の作業
- Host/Clientでキャラクター色同期と警告解消を確認

## 2026/07/30｜20回目

### 今回の変更
- 持ち運び、ドア、納品、スロット、ブラックジャックのServer側RPC検証を強化
- 持ち運びの同時取得競合と、所持中Client切断後に箱が残る問題を修正
- Clientから日付を進められる処理と、製品版で動くデバッグキーを修正
- 家具ショップのInspector設定とServer側価格・効果が一致しない問題を修正
- 配送箱の子Collider判定、破棄済み参照、スポーン位置調整を改善
- クローゼットをEscapeで閉じた直後にESCメニューが開く競合を修正
- 納品成功・失敗を既存のゲーム内バナーで分かりやすく表示
- Unity 6.4の非推奨API警告を解消
- 全体レビュー結果と次回候補を詳細レポートへ記録

### 変更ファイル
- 変更：`Assets/_Scripts/CarryableObject.cs`
- 変更：`Assets/_Scripts/PlayerInteract.cs`
- 変更：`Assets/_Scripts/DoorInteract.cs`
- 変更：`Assets/_Scripts/SharedMoneyManager.cs`
- 変更：`Assets/_Scripts/DayManager.cs`
- 変更：`Assets/_Scenes/GameRoom.unity`
- 変更：`Assets/_Scripts/Furniture/FurnitureCatalog.cs`
- 変更：`Assets/_Scripts/Furniture/FurnitureEditController.cs`
- 変更：`Assets/_Scripts/Delivery/DeliveryButton.cs`
- 変更：`Assets/_Scripts/Delivery/DeliveryZone.cs`
- 変更：`Assets/_Scripts/Slot/SlotMachine.cs`
- 変更：`Assets/_Scripts/Blackjack/BlackjackTable.cs`
- 変更：`Assets/_Scripts/CharacterCloset.cs`
- 変更：`Assets/_Scripts/UI/EscMenuUI.cs`
- 変更：`Assets/_Scripts/PlayerEarningListUI.cs`
- 変更：`Assets/_Scripts/Night/NightEventManager.cs`
- 新規：`ROOMIES_NIGHTLY_REVIEW_2026-07-30.md`
- 変更：`PROGRESS.md`

### 重要な仕様
- 日付進行、所持状態、施設利用、報酬反映の最終判定はServer側で行う
- 朝・夜は各180秒を初期値とし、`DayManager`のInspectorから変更可能
- 家具カタログはScene上の`FurnitureEditController`の設定をServerと設置家具で共有する
- 納品演出は`Show Result Banner`で無効化可能
- 納品成功の全員通知は`Announce Success To Everyone`で切り替え可能
- 配送箱の散らばりと高さは`DeliveryZone`のInspectorから変更可能

### 影響範囲
- マルチプレイ同期とRPC検証
- 持ち運び
- 日付・朝夜進行
- 共同口座
- 家具ショップと設置家具
- デリバリーバイト
- スロット、ブラックジャック、ドア
- クローゼットとESCメニュー

### 確認状況
- コンパイル：確認済み（エラー0・警告0）
- BootScene開始：確認済み
- ロゴ後のMainMenuSteam遷移：確認済み
- Play停止：確認済み
- Missing Script：確認済み（Scene・Prefabとも0件）
- Build Settings：確認済み（BootScene 0 / MainMenuSteam 1 / GameRoom 2）
- Host動作：未確認
- Client動作：未確認
- Steamロビー・再接続：未確認
- 実ビルド：未確認

### 未完了・次の作業
- Host/Clientで同じ箱を同時に拾う競合テスト
- 箱を所持したClientの切断テスト
- 朝夜、家賃、DAY 4以降の通しプレイ
- Steam終了・離脱・再接続の実ビルド確認
- 実行時生成UIのPrefab化
- `DayManager`の残り時間同期頻度を削減

## 2026/07/30｜19回目

### 今回の変更
- 起動ロゴ演出を約2.8秒から約4.6秒へ延長
- ロゴとStudio表記を見せる保持時間、光沢演出、フェードアウトのタイミングを調整
- Unity EditorでどのSceneを開いていても、Play時は製品版と同じ`BootScene`から開始するように設定
- Build Settingsの先頭が`BootScene`になっていることを再確認

### 変更ファイル
- 変更：`Assets/_Scripts/UI/LNStudioSplash.cs`
- 変更：`Assets/_Scripts/Editor/BootSceneBuilder.cs`
- 変更：`PROGRESS.md`

### 重要な仕様
- ビルドのScene Index 0は`Assets/_Scenes/BootScene.unity`
- 起動順は`BootScene` → `MainMenuSteam`
- EditorのPlay開始Sceneも`BootScene`へ固定
- クリック、Space、Enter、Escape、ゲームパッドによるスキップ機能は維持

### 影響範囲
- ゲーム起動時のロゴ演出
- EditorでのPlay開始Scene
- ビルドScene順

### 確認状況
- コンパイル：確認済み（エラー0）
- Build Settings：確認済み（`BootScene`がIndex 0）
- Unity Play開始直後：確認済み（`BootScene`）
- ロゴ後のScene遷移：確認済み（`MainMenuSteam`）
- Play停止：確認済み

### 未完了・次の作業
- 実ビルドしたexeでの起動表示は未確認

## 2026/07/30｜18回目

### 今回の変更
- 起動ロゴ「LN Studio」を、サンセリフから明朝相当のセリフ体へ変更
- ロゴ用のTMPフォントアセットを生成する仕組みを追加（`Roomies/Build Splash Logo Fonts`）
- セリフ体向けにロゴの組みを調整：擬似ボールドを外してRegularのまま使用
- `LN`の字間を-4から+14へ広げ、サイズを210→200へ
- `Studio`の字間を18から30へ広げ、サイズを44→38へ、擬似ボールドを解除
- `LN`と`Studio`の間に細い罫線（1px）を追加し、`Studio`と一緒に中央から横へ開く演出にした
- セリフの細い線が潰れないよう、ボケ→シャープの滲み量を弱めた（alpha 0.90/0.55→0.70/0.40、scale 1.055/1.115→1.035/1.075）
- 光沢の強さを0.55→0.42へ弱めた
- ロゴ本体の色を`#D7DCE6`から`#E4E7EE`へ上げ、高コントラストなセリフが細く見えすぎないようにした

### 変更ファイル
- 新規：`Assets/_Scripts/Editor/SplashFontBuilder.cs`
- 新規：`Assets/_Fonts/TimesNewRoman.ttf`
- 新規：`Assets/_Fonts/PalatinoLinotype.ttf`
- 新規：`Assets/Resources/Fonts/LogoSerif SDF.asset`
- 新規：`Assets/Resources/Fonts/LogoSerifAlt SDF.asset`
- 変更：`Assets/_Scripts/UI/LNStudioSplash.cs`
- 変更：`PROGRESS.md`

### 重要な仕様
- ロゴのフォントは`Resources/Fonts/LogoSerif SDF`（Times New Roman由来）
- 差し替え候補として`LogoSerifAlt SDF`（Palatino Linotype由来、より柔らかい印象）も生成済み。`LNStudioSplash.FontResourcePath`の1行変更で切り替わる
- フォントアセットはダイナミック（`m_AtlasPopulationMode: 1`）。ロゴで使う文字は"LNStudio"の8文字だけなのでアトラスの事前ベイクは不要
- セリフ体には擬似ボールドをかけない。細い線が潰れて明朝らしさが失われるため
- セリフ体は太らせず字間を開けて見せる（`LN`は+14、`Studio`は+30）
- `SplashFontBuilder`は冪等。出力先に`.asset`が既にあれば何もしない
- **ライセンス注意：現在の元TTFはWindowsのシステムフォント（Monotype / Linotype）で、ゲームへ同梱して配布する権利は無い。** 製品ビルド前にOFLのフォント（Shippori Mincho / Playfair Display / Cormorant など）へ差し替える必要がある。差し替えは`Assets/_Fonts`へ.ttfを置き`SplashFontBuilder.SourceFonts`へ追記するだけ
- ダイナミックフォントアセットは元TTFを参照するため、TTFもビルドに含まれる（上のライセンス注意はビルド成果物にも及ぶ）

### 影響範囲
- 起動ロゴ演出の見た目のみ
- 他のUI・ゲーム機能には影響しない（フォントはロゴ専用で、既存UIは`MPLUSU`のまま）

### 確認状況
- C#コンパイル：確認済み（エラー0）
- Unity Console：確認済み（エラー0件）
- TTFのインポート：確認済み（`.meta`生成済み）
- TMPフォントアセット2種の生成：確認済み
- フォントアセットの元TTF参照GUID一致：確認済み（Times / Palatino ともに一致）
- ダイナミックモード（`m_AtlasPopulationMode: 1`）：確認済み
- **Unity Playでの実表示：未確認**（Play Mode開始はUnity Skillsの権限区分で現在のautoモードから実行できないため）
- セリフ体の字面・字間・罫線幅の体感：未確認
- 200pxでのSDF品質（サンプリング90pxからの拡大）：未確認

### 未完了・次の作業
- Unity PlayでBootSceneを再生し、セリフ体の印象と字間・罫線のバランスを確認する
- Times（`LogoSerif SDF`）とPalatino（`LogoSerifAlt SDF`）を見比べてどちらを採用するか決める
- 200px表示でSDFのエッジが甘い場合、`SplashFontBuilder`のサンプリングサイズを上げて再生成する
- 製品ビルド前にOFLフォントへ差し替える（ライセンス対応）
- 12回目で変更したプレイ中UIの実表示確認（前回からの持ち越し）

## 2026/07/30｜17回目

### 今回の変更
- 起動時のスタジオロゴ演出「LN Studio」を追加
- 専用の`BootScene`を新規作成し、Build SettingsのIndex 0へ登録（`MainMenuSteam`は1、`GameRoom`は2へ繰り下げ）
- ロゴを大きな`LN`＋その下に小さな`Studio`の中央揃えロックアップで構成
- フォントに既存の`MPLUSU-Black SDF`（M PLUS、モダンな幾何学サンセリフ）を使用
- 背景を中央`#17191F`／外側`#08090C`の弱いラジアルグラデーションにした
- 0.4秒の黒画面 → `LN`フェードイン（Scale 95%→100%、ボケ→シャープ）→ `Studio`が遅れて出現 → 約1秒保持 → フェードアウト（Scale→102.5%）→ `MainMenuSteam`へ遷移、の2.8秒の演出を実装
- 保持中の控えめな演出として、`LN`の表面を細い光が1回だけ横切る演出とロゴの1%拡大を追加
- クリック・Space・Enter・Escape・ゲームパッド(South/Start)でスキップできるようにした
- 保持中に遷移先シーンを裏で非同期読み込みし、演出の最後で切り替えるようにした
- `UITheme`にラジアルグラデーション生成`RadialGradient`を追加

### 変更ファイル
- 新規：`Assets/_Scenes/BootScene.unity`
- 新規：`Assets/_Scripts/UI/LNStudioSplash.cs`
- 新規：`Assets/_Scripts/Editor/BootSceneBuilder.cs`
- 変更：`Assets/_Scripts/UI/UITheme.cs`
- 変更：`ProjectSettings/EditorBuildSettings.asset`
- 変更：`PROGRESS.md`

### 重要な仕様
- Build Index 0は`BootScene`。ゲーム起動時はここから始まる
- `BootScene`の中身は`Boot Camera`と`LNStudioSplash`の2つだけ。Canvas以下は`LNStudioSplash`がランタイム生成する（既存UIと同じ方針）
- `Boot Camera`は`cullingMask=0`の黒クリア専用。UIは`ScreenSpaceOverlay`なので描画には使わず、「No cameras rendering」警告を消すためだけに置く
- 演出はDOTweenやTimelineではなくコルーチン1本で持つ。DOTweenは未導入で、既存演出（`DayTransitionUI`等）も同じ手法のため合わせた
- 演出の時間はすべて`Time.unscaledDeltaTime`で進める
- 毎フレーム経過時間から全チャンネルを算出する方式にしている。`LN`（0.4〜1.0秒）と`Studio`（0.8〜1.2秒）の表示区間が重なるため、逐次実行のコルーチンでは表現できない
- ボケ→シャープはシェーダーではなく、`LN`の複製2枚を大きめ・薄めに重ねて中盤だけ滲ませる方式。マテリアルを触らないのでフォントアセットを壊さず、マテリアルインスタンスも増えない
- 光沢は`RectMask2D`（softness 52）の細いマスクを横へ動かし、中の`LN`複製を逆方向へオフセットして文字を止めて見せる
- `BootSceneBuilder`は冪等。シーンが既にあり、Index 0に登録済みなら何もしない
- 既存シーンから`LNStudioSplash`が失われていた場合は`BootSceneBuilder`が付け直す
- 手動実行は`Roomies/Build Boot Scene`から可能
- 遷移先がBuild Settingsに無い場合はエラーログを出して遷移しない（黒画面で止まらないよう`SceneExists`で事前確認する）
- プロジェクト内のシーン遷移はすべてシーン名指定なので、Index繰り下げの影響を受けない

### 影響範囲
- ゲーム起動フロー（起動 → ロゴ → メインメニュー）
- Build Settingsのシーン順
- `UITheme`（グラデーション生成の追加のみ。既存の見た目には影響しない）

### 確認状況
- C#コンパイル：確認済み（エラー0、既存警告19件）
- Unity Console：確認済み（エラー0件）
- `BootScene.unity`の生成：確認済み
- `BootScene`の内容（`Boot Camera` ＋ `LNStudioSplash`）：確認済み
- `nextSceneName: MainMenuSteam`のシリアライズ：確認済み
- Build SettingsのIndex 0が`BootScene`：確認済み
- シーン遷移がすべて名前指定であること：確認済み（grep）
- **Unity Playでの演出の実表示：未確認**（Play Mode開始はUnity Skillsの権限区分で現在のautoモードから実行できないため）
- ロゴの字面バランス・タイミングの体感：未確認
- ビルド実機での起動：未確認

### 未完了・次の作業
- Unity PlayでBootSceneを再生し、2.8秒の流れと`MainMenuSteam`への遷移を確認する
- `LN`と`Studio`の横幅バランス、字間、光沢の強さを実画面で最終調整する
- ボケ→シャープの滲み量（複製2枚のalphaとscale）が狙いどおりか確認する
- スキップ操作4種（クリック／Space／Enter／Escape）を確認する
- 12回目で変更したプレイ中UIの実表示確認（前回からの持ち越し）

## 2026/07/30｜16回目

### 今回の変更
- 15回目で追加した施設のプレイ中移動機能を撤回
- クローゼットを固定施設Prefabとして作成し、GameRoomへ実体配置
- UnityのSceneビューとHierarchyから位置・回転・サイズを直接調整可能に変更
- 見た目差し替え用の`Appearance_REPLACE_ME`子オブジェクトを追加

### 変更ファイル
- 新規：`Assets/_Prefabs/Facilities/CharacterCloset.prefab`
- 新規：`Assets/_Materials/Facilities/ClosetBody.mat`
- 新規：`Assets/_Materials/Facilities/ClosetDoor.mat`
- 新規：`Assets/_Materials/Facilities/ClosetHandle.mat`
- 変更：`Assets/_Scenes/GameRoom.unity`
- 変更：`PROGRESS.md`

### 重要な仕様
- クローゼットはプレイヤーが持ち運ぶ物ではなく、Sceneに固定配置する施設
- 位置調整はGameRoom内の`CharacterCloset`のTransformで行う
- 見た目を交換する場合は、機能を持つPrefabルートを残して`Appearance_REPLACE_ME`だけをFBXまたは別Prefabへ置き換える
- `CharacterCloset`コンポーネントとColliderを残せばカラー変更機能は維持される

### 影響範囲
- クローゼット
- GameRoomの施設配置
- キャラクターカラー変更

### 確認状況
- C#コンパイル：確認済み（エラー0）
- Prefab作成・Scene保存：確認済み
- GameRoom上のPrefab接続：確認済み
- Play時のクローゼット重複：なし（1個のみ）
- Host/Client実プレイ：未確認

### 未完了・次の作業
- 本番FBXへ差し替え後、Collider範囲を調整

## 2026/07/30｜15回目

### 今回の変更
- 追加設備を直接持って位置調整できる共通システムを追加
- クローゼット、ブラックジャック台、スロット台をFで移動・設置、Rで45度回転できるように変更
- 設備の位置・向き・保持者をHostから全Clientへ同期
- プレイヤー離脱時に設備の保持状態が残らない復旧処理を追加

### 変更ファイル
- 新規：`Assets/_Scripts/Furniture/MovableRoomObject.cs`
- 変更：`Assets/_Scripts/DayManager.cs`
- 変更：`Assets/_Scripts/PlayerInteract.cs`
- 変更：`Assets/_Scripts/CharacterCloset.cs`
- 変更：`Assets/_Scripts/Blackjack/BlackjackTable.cs`
- 変更：`Assets/_Scripts/Slot/SlotMachine.cs`
- 変更：`PROGRESS.md`

### 重要な仕様
- 操作は既存家具と統一し、Fで持つ・置く、Rで45度回転する
- 設備ごとのNetworkPrefab追加は不要で、`DayManager`の共有リストが位置と保持状態を同期する
- 今後追加する設備もColliderと`MovableRoomObject`を付ければ同じ方式で移動できる
- 配置位置の距離制限と操作権限はServer側で検証する

### 影響範囲
- クローゼット
- ブラックジャック
- スロット
- プレイヤーのインタラクト表示
- マルチプレイ同期

### 確認状況
- C#コンパイル：確認済み（エラー0）
- Unity AssetDatabase反映：確認済み
- 操作案内の競合防止：確認済み
- Host/Client実プレイ：未確認

### 未完了・次の作業
- Host/Clientで設備の移動と同時表示を実プレイ確認

## 2026/07/30｜14回目

### 今回の変更
- ゲーム本編の朝を鮮やかな青空と白い雲のスカイドームへ変更
- 夜を月明かりが残る深い青のスカイドームへ変更
- 朝夜ごとに環境光と反射の強さを切り替える処理を追加
- GameRoomの初期Skyboxも朝空へ統一し、開始直後の表示差を解消

### 変更ファイル
- 変更：`Assets/_Scripts/DayManager.cs`
- 変更：`Assets/_Scenes/GameRoom.unity`
- 変更：`PROGRESS.md`

### 重要な仕様
- 朝は`Epic_BlueSunset`、夜は`Cold Night`を使用する
- 夜の環境光は暗くしつつ、移動や警察回避に必要な視認性を残す
- Skybox参照と明るさは`DayManager`のInspectorから交換・調整できる

### 影響範囲
- ゲーム本編の朝夜背景
- 環境光
- 環境反射

### 確認状況
- C#コンパイル：確認済み（エラー0）
- GameRoomのInspector参照：確認済み
- 朝夜Skybox素材の画像確認：確認済み
- PlayerカメラのSkybox描画設定：確認済み
- Host/Client実プレイ：未確認

### 未完了・次の作業
- Host/Clientで朝夜切り替え時の最終的な明るさを確認

## 2026/07/30｜13回目

### 今回の変更
- メインメニューの背景を青・ピンク系の夕焼けスカイドームへ変更
- Skyboxの色を環境光と反射へ反映
- メニューカメラをSkybox描画へ変更

### 変更ファイル
- 変更：`Assets/_Scripts/UI/MainMenuRoomShowcase.cs`
- 変更：`Assets/_Scripts/Editor/MainMenuShowcaseBuilder.cs`
- 変更：`Assets/_Scenes/MainMenuSteam.unity`
- 変更：`PROGRESS.md`

### 重要な仕様
- メインメニューは`Epic_GloriousPink`のSkyboxを使用する
- ゲーム本編の朝夜Skybox設定には影響しない
- Skybox素材はInspector参照として`MainMenuSteam`へ保存する

### 影響範囲
- メインメニュー背景
- メニューの環境光・反射

### 確認状況
- C#コンパイル：確認済み（エラー0）
- Unity Play表示：確認済み
- Skybox表示：確認済み

### 未完了・次の作業
- なし

## 2026/07/30｜12回目

### 今回の変更
- プレイ中UIをメインメニューと同じデザイン言語（濃色の面＋太い白フチ＋厚みピル）へ統一
- HUDのDAYカードと共同口座カードから白いカードを廃止
- DAYカードとタイマーを1枚に統合し、文字を大きくした（DAY 34px / 残り時間 40px / 残高 46px）
- 残り時間バーを5pxの罫線から16pxの太いバーへ変更し、残り20%で赤へ寄せるようにした
- 共同口座の表示を「残高が主役、必要額は添え物」へ変更し、不足時は残高を赤にして不足額を表示
- 家賃の期限をチップ化し、残り2日で橙、残り1日以下で赤く鼓動するようにした
- 共同口座カードの1px罫線（Divider）を削除
- 共同口座の増減表示を厚みのあるピルへ変更
- インタラクト表示を白いチップから濃色の厚みチップへ変更し、文字を22px→26pxへ拡大
- 全画面演出3種（朝・収支・家賃）の背景を、バラバラなベタ塗りから共通の「濃紫の遮光＋演出色のグラデ」へ統一
- 収支ランキングの行を、タブ揃えの表からメダルの丸＋名前＋金額の名札へ変更
- 家賃支払い画面の白い巨大カード1120x650を濃色パネル940x560へ縮小し、請求額を76pxの主役にした
- 夜イベントバナーを白いトースト通知から濃色の厚みバナー＋色付き丸バッジへ変更
- 夜イベントの種類色を暗い色から明るい色（シアン／赤／ピンク／ライム）へ変更し、タイトルは常に白へ
- TAB長押しの稼ぎランキングを濃色パネル＋丸メダルの名札行へ変更
- ESCメニューの白カードを濃色パネルへ変更し、全ボタンを厚みピルへ変更
- ESCメニュー左上の意味のない5pxアクセントバーを削除
- キャラクターカラー画面を濃色パネル＋厚みピルへ変更

### 変更ファイル
- 変更：`Assets/_Scripts/UI/UITheme.cs`
- 変更：`Assets/_Scripts/UI/HudThemer.cs`
- 変更：`Assets/_Scripts/UI/EscMenuUI.cs`
- 変更：`Assets/_Scripts/DayTransitionUI.cs`
- 変更：`Assets/_Scripts/DayResultUI.cs`
- 変更：`Assets/_Scripts/RentPaymentUI.cs`
- 変更：`Assets/_Scripts/Night/NightEventUI.cs`
- 変更：`Assets/_Scripts/PlayerEarningListUI.cs`
- 変更：`Assets/_Scripts/CharacterCloset.cs`
- 変更：`PROGRESS.md`

### 重要な仕様
- プレイ中UIの面は`UITheme.Surface`（濃色＋太い白フチ＋影）で作る。白いカードは使わない
- 小さな情報表示は`UITheme.Chip`（カプセル型の面）で作る
- 全画面演出の背景は`UITheme.StageBackdrop`で統一する。ベタ塗りの板は使わない
- `DayTransitionUI`だけは`BlackoutDelay`の間にプレイヤーをリスポーンさせるため、`StageBackdrop`のopacityを1（完全遮光）にする。他の演出は0.9で部屋をうっすら残す
- 濃色パネルの上の文字は白（`Ink`）と白66%（`InkSoft`）を使い、`UITheme.TextMain`／`TextSub`は使わない
- ボタンは全画面で`UITheme.StylePill`を使い、押した時の沈み込みとバネの手触りを統一する
- 夜イベントの種類は「下端の太いキャップ」と「丸バッジ」の色で示し、タイトルの色は変えない
- `UITheme.MenuSurface`が作る内側の面`Fill`と`StylePill`が作る天面`Cap`には`LayoutElement.ignoreLayout`が付く。親にLayoutGroupがあっても全面へ張るため
- 記号（✓など）は日本語フォントに無い場合があるので使わず、言葉で示す
- プレイヤー一覧の再生成条件、家賃・共同口座の計算、ネットワーク処理は変更しない

### 影響範囲
- ゲーム中HUD（日数・朝夜・残り時間・共同口座・家賃期限）
- インタラクト表示
- 朝の日付切り替え演出
- 夜終わりの収支発表
- 家賃支払い演出
- 夜イベント通知
- TAB長押しの稼ぎランキング
- ESCメニュー・設定・キー設定・確認ダイアログ
- キャラクターカラー選択

### 確認状況
- コード全文の読み返しレビュー：実施済み
- 旧・白カードAPI（`UITheme.Card` / `StyleButton` / `TextMain` / `TextSub` / `Panel` / `PanelSoft`）の残存呼び出し：0件（grepで確認）
- C#コンパイル：**未確認**（書き込み系ツールの安全判定が断続的に停止しており、Unityへ接続できていない）
- Unity Play表示：未確認
- 各演出の実発生タイミングでの表示：未確認
- Host動作：未確認
- Client動作：未確認
- 16:9以外の解像度：未確認

### 未完了・次の作業
- Unityでコンパイルを通し、エラー0を確認する
- Unity PlayでHUDの文字サイズと、明るい部屋の上でのコントラストを確認する
- 朝の演出でリスポーンが見えないこと（完全遮光が効いていること）を確認する
- 収支発表・家賃支払い・夜イベントを実発生させて表示を確認する
- ESCメニューと設定・キー設定の全行が濃色パネル上で読めることを確認する
- `UITheme`の旧API（`Card` / `StyleButton` / 白系パレット）が未使用になったので、整理するか残すかを決める

## 2026/07/30｜11回目

### 今回の変更
- メインメニューを「3Dの部屋が主役、UIは画面の縁」という構成へ再設計
- ブランド・タイトル・タグライン・主操作・補助操作を左下ブロックへ集約し、画面上半分を3Dの部屋だけにした
- 白いカードUIを廃止し、3Dの上に乗る面を「濃い紫の面＋太い白フチ」へ変更
- 意味のない装飾（全面の半透明グラデ板`SurfaceTone`、左上の棒`SurfaceAccent`）を全画面から撤去
- フラットなボタンを、厚みのあるカプセル型ボタンへ変更（土台＋天面の2層構造）
- ボタンの反応を「ホバーで浮く／押すと天面が土台へ沈む／離すとバネで跳ね返る」へ刷新し、Z軸の傾き演出を廃止
- 表示時に下からバネで飛び込む入場演出を追加
- ロビーを白カード内の一覧から「部屋の内見」構成へ変更（コードは上中央、メンバーの名札は下端に横一列）
- 参加コード入力と設定画面を濃色パネル＋大型行へ変更
- メニューのカメラをキャラ寄りにし、注視点をキャラの左へずらしてキャラを画面右寄りに配置
- メニューのポストプロセスを専用のローカルVolumeへ分離し、ビネットを追加
- メニューのライティングを明るくし、キャラの輪郭を出すリムライトを追加

### 変更ファイル
- 変更：`Assets/_Scripts/UI/UITheme.cs`
- 変更：`Assets/_Scripts/UI/MenuThemer.cs`
- 変更：`Assets/_Scripts/UI/MainMenuSettingsUI.cs`
- 変更：`Assets/_Scripts/UI/MainMenuRoomShowcase.cs`
- 変更：`Assets/_Scripts/LobbyUIManager.cs`
- 変更：`PROGRESS.md`

### 重要な仕様
- 画面の上半分にはUIを置かず、常に部屋とキャラが見える状態を保つ
- 1画面1決定。`あそぶ`を主操作とし、`部屋をつくる`・`部屋にはいる`へ段階展開する
- 3Dの上に乗る面は白いカードではなく、濃色の面＋太い白フチで表現する
- ボタンは`UITheme.StylePill`で土台（色を46%暗くした側面）と天面`Cap`の2層にする
- ラベルは自動で`Cap`の中へ移設され、押下時に文字も一緒に沈む
- 角丸半径は`UITheme.SetCornerRadius`でピクセル指定し、`pixelsPerUnitMultiplier`で9-slice境界を拡縮する
- `UITheme.AddSurfaceDetail`は装飾を生成せず、残っていれば削除する（呼び出し元12ファイルの互換のためシグネチャは維持）
- ゲーム中HUDが使う既存パレット（`Panel`・`Accent`など）と`StyleButton`は変更しない
- 初期非表示パネル内のTMPはマテリアル未生成のため、縁取りは`UITextOutline`が表示時に適用する
- プレイヤー名札はメンバー構成とアバター読込状況の署名が変化した時だけ作り直す
- メニューのポストプロセスは実行時生成プロファイルのローカルVolumeで持ち、共有VolumeProfileアセットを書き換えない
- メニューの注視点はキャラの実位置から毎回算出するため、キャラを動かしても構図が崩れない
- `MainMenuSteam.unity`は変更しない。`MainMenuManager`・`LobbyUIManager`のInspector配線を壊さないよう、RectTransformとGraphicの差し替えだけで見た目を作る
- `MainMenuRoomShowcase.CurrentBuildVersion`は据え置きのため、`MainMenuShowcaseBuilder`はシーンを再構築しない

### 影響範囲
- メインメニュー
- ホスト・参加導線
- Steamロビー
- 参加コード入力
- 設定画面
- MainMenuSteamのカメラ・ライティング・ポストプロセス
- `UITheme.AddSurfaceDetail`を呼ぶゲーム中UI全体（装飾の撤去のみ）
- `UIButtonJuice`を使う全ボタンの押下演出

### 確認状況
- コード全文の読み返しレビュー：実施済み
- C#コンパイル：**未確認**（Unity Skillsおよび書き込み系ツールの安全判定が停止中でUnityへ接続不可）
- Unity Skills接続：`/health`のみ確認済み（Unity 6000.4.7f1、mode=auto、エラー0）
- Unity Play表示：未確認
- ボタンの沈み込み・バネ演出：未確認
- ロビーの横一列名札：未確認
- 16:9以外の解像度：未確認
- Host動作：未確認
- Client動作：未確認

### 未完了・次の作業
- Unityでコンパイルを通し、エラー0を確認する
- Unity Playでメインメニュー・参加コード入力・設定画面の表示と見切れを確認する
- Host・Clientでロビーの名札、ルームコード、`ゲーム開始`導線を確認する
- ボタンの厚み・沈み込み量と入場演出の速さを実画面で最終調整する
- 既存不具合：`LobbyUIManager.joinErrorText`がJoinPanel内の`ErrorText`を参照しているため、ホストのロビー解散メッセージが非表示のJoinPanel内に出て見えない。メインメニュー側の`StatusText`へ向け直す

## 2026/07/30｜10回目

### 今回の変更
- メインメニューをWebサイト風のカード構成から3Dパーティーゲーム構成へ刷新
- GameRoomと同じ3Dルームを背景へ配置し、3人のRoomiesをメインビジュアル化
- 大きな`PLAY`から`HOST`・`JOIN`へ展開する操作フローを追加
- `SETTINGS`・`QUIT`を小さな補助操作へ整理
- 左側の短いコピー、読みやすさ用グラデーション、DOF、暖色・寒色ライトを追加
- キャラクターの色分け、待機中のバウンド、カメラの緩やかな揺れを追加

### 変更ファイル
- 新規：`Assets/_Scripts/UI/MainMenuRoomShowcase.cs`
- 新規：`Assets/_Scripts/UI/MainMenuSettingsUI.cs`
- 新規：`Assets/_Scripts/Editor/MainMenuShowcaseBuilder.cs`
- 変更：`Assets/_Scenes/MainMenuSteam.unity`
- 変更：`Assets/_Scripts/UI/MenuThemer.cs`
- 変更：`Assets/_Scripts/UI/UITheme.cs`
- 変更：`PROGRESS.md`

### 重要な仕様
- 3Dゲーム画面を主役にし、メニューUIは画面左側へ集約する
- 白い縦長カードと長い説明文は使用しない
- `PLAY`を主操作、`SETTINGS`・`QUIT`を補助操作として扱う
- 背景用ルームは表示専用で、ゲーム本編のManagerやNetworkObjectは追加しない
- キャラクター色は`BobBody`だけに反映する

### 影響範囲
- メインメニュー
- ホスト・参加導線
- 設定画面
- MainMenuSteamの3D背景・カメラ・ライティング

### 確認状況
- C#コンパイル：確認済み（エラー0）
- Unity Skills診断：正常
- Unity Play表示：確認済み
- `PLAY`から`HOST`・`JOIN`への展開：確認済み
- Host動作：未確認
- Client動作：未確認

### 未完了・次の作業
- Host・Client実機で新しいメニュー導線を確認
- 本番用の家具モデル追加時にメニュー背景の構図を最終調整

## 2026/07/30｜9回目

### 今回の変更
- 全体UIを明るくポップなオリジナルパーティーゲーム調へ再デザイン
- 白・クリームを基調にピンク、紫、水色のアクセントカラーへ統一
- ボタンのHover・Selected・Pressedに拡大、傾き、沈み込み演出を追加
- メインメニューとロビーへ柔らかい背景グラデーションと装飾を追加
- ESC設定、HUD、カラー選択、通知、家賃、日付・収支演出を新テーマへ統一
- ESCメニュー表示時のゲーム画面へ軽量なソフトブラーを追加

### 変更ファイル
- 変更：`Assets/_Scripts/UI/UITheme.cs`
- 変更：`Assets/_Scripts/UI/MenuThemer.cs`
- 変更：`Assets/_Scripts/UI/HudThemer.cs`
- 変更：`Assets/_Scripts/UI/EscMenuUI.cs`
- 新規：`Assets/Resources/Shaders/RoomiesSoftBlur.shader`
- 変更：`Assets/_Scripts/CharacterCloset.cs`
- 変更：`Assets/_Scripts/DayTransitionUI.cs`
- 変更：`Assets/_Scripts/DayResultUI.cs`
- 変更：`Assets/_Scripts/Night/NightEventUI.cs`
- 変更：`Assets/_Scripts/RentPaymentUI.cs`
- 変更：`PROGRESS.md`

### 重要な仕様
- UIはゲーム画面を主役にし、HUDは日数・時間・共同口座へ絞る
- お金は緑、必要額はオレンジ、警告は赤、選択中はピンクで示す
- 状態は色だけでなく拡大、傾き、枠線でも判別できる
- 常設画面は明るく柔らかく、全画面演出は短い文言を大きく表示する
- 既存機能とネットワーク処理は変更しない

### 影響範囲
- メインメニュー・ロビー
- HUD・共同口座表示
- ESC・設定・キーバインド
- キャラクターカラー選択
- 日付遷移・収支・夜イベント・家賃演出

### 確認状況
- C#コンパイル：確認済み（エラー0）
- Unity Skills接続：未確認（ローカルAPI応答なし）
- Unity Play表示：未確認
- Host動作：未確認
- Client動作：未確認

### 未完了・次の作業
- Unity Playで全画面の見切れと文字コントラストを確認
- ゲームパッドで選択移動と押下演出を確認
- Unity Skillsサーバー再起動後にUnity側コンソールを確認

## 2026/07/30｜8回目

### 今回の変更
- 全体UIをPC・コンソール向けパーティーゲーム調へ刷新
- 切り欠きパネル、控えめな階調、意味色による共通テーマを追加
- メインメニュー、HUD、ESC、クローゼット、ロビー、夜イベント、ブラックジャックへ反映
- マウス・キーボード・コントローラーの選択状態を視覚化
- ESCメニューを左寄せ半透明表示にしてゲーム画面の視認性を改善

### 変更ファイル
- 変更：`Assets/_Scripts/UI/UITheme.cs`
- 変更：`Assets/_Scripts/UI/MenuThemer.cs`
- 変更：`Assets/_Scripts/UI/HudThemer.cs`
- 変更：`Assets/_Scripts/UI/EscMenuUI.cs`
- 変更：`Assets/_Scripts/CharacterCloset.cs`
- 変更：`Assets/_Scripts/LobbyUIManager.cs`
- 変更：`Assets/_Scripts/Night/NightEventUI.cs`
- 変更：`Assets/_Scripts/Blackjack/BlackjackTable.cs`
- 変更：`Assets/_Scripts/PlayerEarningListUI.cs`
- 変更：`PROGRESS.md`

### 重要な仕様
- 主操作は黄、危険操作は赤、所持金は黄緑、情報は青・紫で意味を統一する
- 常設HUDは画面端へ置き、ゲームプレイ中央を空ける
- 主ボタンと補助ボタンはサイズ・明度・アクセント線で優先度を分ける
- 選択状態は色だけでなく枠線とスケール変化でも示す
- 小さな状態表示以外では角丸カードを多用しない

### 影響範囲
- メインメニュー・ロビーUI
- ゲーム内HUD
- ESC・設定・キーバインドUI
- キャラクターカラー選択
- 夜イベント・ブラックジャック結果演出
- 夜終了時の収支ランキング

### 確認状況
- C#コンパイル：確認済み（エラー0）
- Unity再コンパイル：確認済み（エラー0）
- Unity診断：正常
- Host動作：未確認
- Client動作：未確認
- 解像度別の見切れ：未確認

### 未完了・次の作業
- Unity Playでメニュー、HUD、ESC、クローゼットの実画面を確認
- 16:9以外の解像度とゲームパッド操作を確認

## 2026/07/30｜7回目

### 今回の変更
- Host・Clientでの実プレイ確認結果を反映
- DAY4以降の日数進行を確認済みに更新
- 共同口座の現在金額・必要金額表示を確認済みに更新
- キャラクターカラーのBobBody限定変更とマルチ同期を確認済みに更新

### 変更ファイル
- 変更：`PROGRESS.md`

### 重要な仕様
- DAY番号はDAY4以降も連番で増え続ける
- 家賃支払いはDAY3・6・9…の3日周期
- 共同口座は`¥現在額 / ¥必要額`で表示する
- キャラクター色は`BobBody`だけに反映し、Host・Client間で同期する

### 影響範囲
- 日数進行と家賃支払い
- 共同口座HUD
- キャラクターカスタマイズ
- マルチプレイ同期

### 確認状況
- コンパイル：確認済み
- DAY4以降の進行：確認済み
- 3日周期の家賃支払い：確認済み
- 共同口座HUD：確認済み
- BobBody限定の色変更：確認済み
- Host動作：確認済み
- Client動作：確認済み
- キャラクターカラー同期：確認済み
- 既存機能：確認済み

### 未完了・次の作業
- なし

## 2026/07/30｜6回目

### 今回の変更
- DAY3の次をDAY1へ戻さず、DAY4・DAY5以降も増え続けるように変更
- 家賃支払いはDAY3・6・9…の3日周期を維持
- 左上HUDからクール目と必要金額表示を削除し、通常のDAY表示へ復帰
- 共同口座を「現在金額 / 必要金額」形式へ変更
- キャラクター色の変更対象をFBX内の`BobBody`だけに限定

### 変更ファイル
- 変更：`Assets/_Scripts/DayManager.cs`
- 変更：`Assets/_Scripts/UI/HudThemer.cs`
- 変更：`Assets/_Scripts/PlayerNameDisplay.cs`
- 変更：`PROGRESS.md`

### 重要な仕様
- DAY番号はゲームオーバーになるまで連番で増え続ける
- 家賃は3日ごとに支払い、残り日数表示も3日周期で繰り返す
- 共同口座は`¥現在額 / ¥必要額`で表示する
- 色変更では目や別メッシュのMaterialPropertyBlockを変更しない

### 影響範囲
- 日数進行と家賃支払い
- 共同口座HUD
- キャラクターカスタマイズ
- マルチプレイ時の外見同期

### 確認状況
- FBX内の`BobBody`：確認済み
- C#コンパイル：確認済み（エラー0）
- Unityコンパイル：確認済み（エラー0）
- DAY4以降の実進行：未確認
- Host・Client間の色同期：未確認

### 未完了・次の作業
- Unity PlayでDAY3夜からDAY4朝への遷移を確認
- BobBodyだけが変色し、目の色が維持されることを確認

## 2026/07/30｜5回目

### 今回の変更
- キャラクターカラー画面で色ボタンをクリックできない問題を修正
- 必要金額とクール表示を左上の既存DAYカードへ統合
- 左上を「1クール目・朝 / ¥500」形式へ変更
- 共有口座カードから重複していた必要金額・クール表示を削除

### 変更ファイル
- 変更：`Assets/_Scripts/CharacterCloset.cs`
- 変更：`Assets/_Scripts/DayManager.cs`
- 変更：`Assets/_Scripts/UI/HudThemer.cs`
- 変更：`PROGRESS.md`

### 重要な仕様
- カラー画面のCanvasには`GraphicRaycaster`を必ず設定する
- クール・朝夜・必要金額は左上のDAYカードでまとめて表示する
- ゲームオーバー中は統合HUDで`GAME OVER`表示を上書きしない

### 影響範囲
- キャラクターカスタマイズUI
- ゲーム内HUD
- 家賃表示

### 確認状況
- C#コンパイル：確認済み（エラー0）
- Unityコンパイル：確認済み（エラー0）
- Unity Playでのクリック操作：未確認

### 未完了・次の作業
- Unity Playで16色すべてのクリックとHUDの収まりを目視確認

## 2026/07/30｜4回目

### 今回の変更
- 家にクローゼットを追加し、各プレイヤーが16色からキャラクターカラーを選べるように変更
- ESC設定にキー割り当て変更画面を追加
- HUDへ必要金額と現在のクール・朝夜表示を追加
- 朝と夜を各3分へ変更
- 持ち運び箱を画面中央へ移動
- しゃがみを切り替え式から長押し式へ変更
- 初期マウス感度とカメラ揺れを弱く調整
- 頭上のプレイヤー名を非表示化
- ゲーム離脱後のカーソル、ホスト・参加ボタン、Steam接続状態の復帰処理を修正
- メインメニューとESCメニューの終了ボタンを実際のゲーム終了処理へ接続

### 変更ファイル
- 新規：`Assets/_Scripts/CharacterCloset.cs`
- 新規：`Assets/_Scripts/CharacterCloset.cs.meta`
- 変更：`Assets/_Scripts/PlayerNameDisplay.cs`
- 変更：`Assets/_Scripts/PlayerMovement.cs`
- 変更：`Assets/_Scripts/PlayerInteract.cs`
- 変更：`Assets/_Scripts/DayManager.cs`
- 変更：`Assets/_Scripts/UI/GameSettings.cs`
- 変更：`Assets/_Scripts/UI/EscMenuUI.cs`
- 変更：`Assets/_Scripts/UI/HudThemer.cs`
- 変更：`Assets/_Scripts/MainMenuManager.cs`
- 変更：`Assets/_Scripts/Network/SteamLobby.cs`
- 変更：`Assets/_Scripts/Network/SteamManager.cs`
- 変更：`Assets/_Prefabs/Player.prefab`
- 変更：`PROGRESS.md`

### 重要な仕様
- キャラクター色はプレイヤーごとにServerで同期し、各自の端末へ保存する
- クローゼットは`GameRoom`読込時に家の中へ自動生成し、外見を差し替えても機能を再利用できる
- キー設定は重複時に元のキーと入れ替え、端末へ保存する
- 朝・夜のターン時間はどちらも180秒
- 家賃の追加額もNetworkVariableで全Clientへ同期し、HUDの必要金額へ反映する
- Steam Lobby離脱後はNetworkManagerの停止を待ってメニュー状態を復旧する

### 影響範囲
- プレイヤー外見とマルチプレイ同期
- キャラクター操作と入力設定
- HUD、日付・朝夜進行、家賃表示
- 持ち運び表示
- ESCメニュー、メインメニュー、Steam Lobby

### 確認状況
- C#コンパイル：確認済み（エラー0）
- Unity Skills診断：確認済み（Healthy、Console Error 0）
- Player Prefab設定：確認済み（横オフセット0、初期感度0.22）
- Host動作：未確認
- Client動作：未確認
- ビルド実機終了・再起動：未確認

### 未完了・次の作業
- Unity Playでクローゼットの設置位置とUIレイアウトを目視確認
- Host・Client間で色変更、家賃表示、離脱後の再参加を確認
- Windowsビルドで終了後のSteam再接続を確認

## 2026/07/30｜3回目

### 今回の変更
- Windowsビルド完了時に`steam_appid.txt`を実行ファイルの隣へ自動コピー
- App IDファイルがない・内容が不正な場合はビルドを失敗させる検証を追加
- 現在の`Build`フォルダにもテスト用App ID `480`を追加

### 変更ファイル
- 新規：`Assets/_Scripts/Editor/SteamAppIdBuildProcessor.cs`
- 変更：`PROGRESS.md`
- ビルド生成物：`Build/steam_appid.txt`

### 重要な仕様
- 友達へ直接渡すWindowsビルドには`steam_appid.txt`を含める
- `steam_appid.txt`は`Roomies.exe`と同じフォルダへ配置する
- Steamストアへ正式配信するDepotには`steam_appid.txt`を含めない

### 影響範囲
- Windowsビルド
- Steamworks初期化
- 友達へ渡すテスト版

### 確認状況
- App ID：`480`を確認済み
- 現在のBuildフォルダへの配置：確認済み
- 自動コピー処理：コード確認済み
- Unityコンパイル：確認済み（エラー0、既存警告19件）
- 友達のPC：未確認

### 未完了・次の作業
- 次回ビルド後に`Roomies.exe`の隣へ自動配置されることを確認
- 友達のPCでSteamを起動・ログインしてオンライン接続を確認

## 2026/07/30｜2回目

### 今回の変更
- ビルド起動時に空の地平線が表示される問題を修正
- 初期シーンを`SampleScene`から`MainMenuSteam`へ変更
- 未使用の`SampleScene`をBuild Settingsから除外

### 変更ファイル
- 変更：`ProjectSettings/EditorBuildSettings.asset`
- 変更：`PROGRESS.md`

### 重要な仕様
- Build Index 0は`MainMenuSteam`
- ゲーム開始後はシーン名指定で`GameRoom`へ遷移する

### 影響範囲
- Windowsビルド起動
- メインメニュー表示
- Steamロビーからゲームへのシーン遷移

### 確認状況
- Build Index 0：`MainMenuSteam`を確認済み
- Build Settingsのシーン存在・GUID：確認済み
- シーン遷移が名前指定であること：確認済み
- UnitySkills接続：未確認（ローカルサーバー停止中）
- 再ビルドした実行ファイル：未確認

### 未完了・次の作業
- 新しくビルドし直した実行ファイルでメインメニュー起動を確認

## 2026/07/30｜1回目

### 今回の変更
- Build Settingsから削除済みの`MainMenu.unity`参照を除去
- 起動用メニューを現行の`MainMenuSteam.unity`だけに統一

### 変更ファイル
- 変更：`ProjectSettings/EditorBuildSettings.asset`
- 変更：`PROGRESS.md`

### 重要な仕様
- メインメニューには`Assets/_Scenes/MainMenuSteam.unity`を使用する
- Build Settingsには実在するシーンだけを登録する

### 影響範囲
- Windowsビルド
- Build And Run
- メインメニューの起動順

### 確認状況
- Build Settingsの全シーン存在確認：確認済み
- 不正な`MainMenu.unity`参照：除去済み
- UnitySkills接続：未確認（ローカルサーバー停止中）
- Unity実ビルド：未確認

### 未完了・次の作業
- Unityで再度Build And Runを実行して最終確認

## 2026/07/29｜3回目

### 今回の変更
- UI全体を、黒・白・黄色を基調としたシンプルな製品ゲーム風デザインへ変更
- 太い枠、強い影、大きな角丸、多色ボタンを抑え、細い境界線と小さな角丸へ統一
- メインメニューの電飾・家具図・大量の機能カードを削除し、タイトル・ゲーム説明・開始操作だけに整理
- ゲーム内HUDを小型化し、日付・残り時間・共同口座・家賃期限の優先順位を明確化
- ESCメニューと夜イベント通知も、同じフラットな配色と控えめな演出へ変更
- ボタンのホバー拡大を抑え、短く自然な反応へ調整

### 変更ファイル
- 変更：`Assets/_Scripts/UI/UITheme.cs`
- 変更：`Assets/_Scripts/UI/MenuThemer.cs`
- 変更：`Assets/_Scripts/UI/HudThemer.cs`
- 変更：`Assets/_Scripts/UI/EscMenuUI.cs`
- 変更：`Assets/_Scripts/Night/NightEventUI.cs`
- 変更：`PROGRESS.md`

### 重要な仕様
- UIの基本色・角丸・枠・影・ボタン状態は`UITheme`が一元管理する
- 主操作だけ黄色にし、通常操作は暗いニュートラルカラーで表示する
- メインメニューとHUDは従来どおりランタイム生成し、SceneやPrefabの追加設定は不要
- ボタン参照、ロビー機能、共有口座、昼夜処理などのゲーム機能は変更しない

### 影響範囲
- メインメニュー
- Steamロビー
- ゲーム内HUD
- ESCメニュー
- 夜イベント通知
- 家賃・日付・収支など`UITheme`を利用する演出
- インタラクト表示

### 確認状況
- コンパイル：確認済み（エラー0、既存警告19件）
- メインメニュー表示：Unity Playで確認済み
- GameRoom HUD表示：Unity Playで確認済み
- Unity Console追加エラー：なし
- Play終了後のMainMenuSteam復帰：確認済み
- Steamロビー表示：未確認
- ESCメニュー表示：未確認
- Host動作：未確認
- Client動作：未確認

### 未完了・次の作業
- 実際のHost／Client接続中にロビーとESCメニューを確認
- 実プレイ中の背景に重ねた状態でHUDの最終サイズを調整
- 夜イベント・家賃支払い・収支ランキングの表示を実イベントで確認

## 2026/07/29｜2回目

### 今回の変更
- ブラックジャックの結果時に、テーブル全面へ大きな勝敗カードを表示する演出を追加
- 勝利・ブラックジャック・敗北・引き分け・エラーを、専用の文字と配色で判別できるように変更
- 勝利時は結果カードが弾み、敗北時は横に揺れる演出を追加
- 賭け金を含めた純増減額を「+○R」「-○R」「±0R」で大きく表示

### 変更ファイル
- 変更：`Assets/_Scripts/Blackjack/BlackjackTable.cs`
- 変更：`PROGRESS.md`

### 重要な仕様
- 勝敗判定と所持金処理は従来どおりServer側で行う
- 結果の純増減額は`resultNetAmount`で全Clientへ同期する
- 結果UIは`BlackjackTable`がランタイム生成するため、Prefabの追加設定は不要
- Prefabの結果表示時間は3.5秒のまま使用する

### 影響範囲
- ブラックジャックの結果表示
- ブラックジャックの収支表示
- Host／Client間のブラックジャック結果同期

### 確認状況
- コンパイル：確認済み（エラー0、既存警告19件）
- Unity一時プレビューで結果UI階層生成：確認済み
- Unity Console追加エラー：なし
- Host動作：未確認
- Client動作：未確認

### 未完了・次の作業
- 実際のHost／Clientプレイで勝利・敗北・引き分け演出を確認
- 実機距離から文字サイズと揺れ幅を最終調整

## 2026/07/29｜1回目

### 今回の変更
- イメージボードに合わせ、UI全体を暖色の共同生活・カオス生活ゲーム風へ変更
- メインメニューを「3日後の家賃、払える？」を中心にした情報ボード構成へ再設計
- 黒茶のパネル、生成りの枠、太い白文字、黄色・紫・ライムの差し色へ配色を統一
- メニュー背景に電飾、バイト種別カード、共同生活ルール、散らかった部屋の図を追加
- ゲーム内HUDを「日付・残り時間」「共同口座・家賃までの日数」の2カードへ整理
- 常時表示されていた操作説明を削除
- ESC、夜イベント、家賃支払い、朝演出、収支ランキングも同じトーンへ統一
- Network Debugを通常は非表示にし、F1で必要な時だけ表示する仕様へ変更

### 変更ファイル
- 変更：`Assets/_Scripts/UI/UITheme.cs`
- 変更：`Assets/_Scripts/UI/MenuThemer.cs`
- 変更：`Assets/_Scripts/UI/HudThemer.cs`
- 変更：`Assets/_Scripts/UI/EscMenuUI.cs`
- 変更：`Assets/_Scripts/Network/NetworkDebugOverlay.cs`
- 変更：`Assets/_Scripts/Night/NightEventUI.cs`
- 変更：`Assets/_Scripts/RentPaymentUI.cs`
- 変更：`Assets/_Scripts/DayTransitionUI.cs`
- 変更：`Assets/_Scripts/DayResultUI.cs`
- 変更：`PROGRESS.md`

### 重要な仕様
- シーンの既存機能やボタン参照は変えず、`MenuThemer`と`HudThemer`がランタイムで再配置する
- 共通色・枠・影・角丸は`UITheme`が一元管理する
- メインメニューとHUDの追加パーツは画像アセット不要で自動生成される
- 家賃までの日数は現在の日付からHUD側で表示する
- Network DebugはEditor／Development BuildでF1を押した時だけ表示する

### 影響範囲
- メインメニュー
- Steamロビー
- ゲーム内HUD
- ESCメニュー
- 夜イベント通知
- 家賃支払い演出
- 日付切り替え演出
- 収支ランキング
- 開発用Network Debug

### 確認状況
- コンパイル：確認済み（エラー0、既存警告19件）
- メインメニュー表示：Unity Playで確認済み
- ロビー表示：Unity Playで確認済み
- GameRoom HUD表示：Unity Playで確認済み
- メインメニュー／ロビーのUnity Console追加エラー：なし
- Host動作：未確認
- Client動作：未確認

### 未完了・次の作業
- 実際のHost／Client接続中にロビーとHUDを確認
- 実プレイ中の背景にHUDを重ね、文字サイズと占有面積を最終調整
- 16:9以外の解像度でメインメニューと各カードの表示を確認

## 2026/07/28｜10回目

### 今回の変更
- ESCメニューを本番向けの「再開・設定・メインメニュー・終了」構成へ拡張
- マウス感度・音量・画面モード・解像度・画質・カメラ揺れの設定を追加
- 設定をPlayerPrefsへ保存し、次回起動時とプレイヤー生成時に自動反映
- メインメニュー退出とゲーム終了に確認ダイアログを追加
- 設定画面や確認画面では、ESCで一つ前へ戻る操作を追加

### 変更ファイル
- 新規：`Assets/_Scripts/UI/GameSettings.cs`
- 新規：`Assets/_Scripts/UI/GameSettings.cs.meta`
- 変更：`Assets/_Scripts/UI/EscMenuUI.cs`
- 変更：`Assets/_Scripts/PlayerMovement.cs`
- 変更：`PROGRESS.md`

### 重要な仕様
- ESCメニューはGameRoom読み込み時に自動生成され、Prefab配置は不要
- マルチプレイを止めないため、ESCメニュー中も`Time.timeScale`は変更しない
- 音量は`AudioListener.volume`、画質は`QualitySettings`、画面設定は`Screen`へ即時反映
- マウス感度とカメラ揺れはOwnerプレイヤーだけに反映
- 保存済み設定は`GameSettings`が一元管理する

### 影響範囲
- ESCメニューUI
- プレイヤーの視点感度
- カメラ演出
- ゲーム全体の音量
- 解像度・画面モード・画質
- Steamロビー退出

### 確認状況
- コンパイル：確認済み（エラー0、既存警告19件）
- GameRoomでのESCメニュー自動生成：確認済み
- メイン画面・設定画面の生成と切り替え：確認済み
- Unity Consoleの追加エラー：なし
- Host動作：未確認
- Client動作：未確認

### 未完了・次の作業
- 実際のHostとClientで各自の設定がローカルだけに反映されることを確認
- 16:9以外の解像度でUIが切れないことを確認

## 2026/07/28｜9回目

### 今回の変更
- GameRoomでESCを押すと開くポップなメニューを追加
- 「ゲームに戻る」「メインメニューへ」「ゲームを終了」の3ボタンを追加
- ESCメニュー表示中はローカルプレイヤーの移動・視点・インタラクト・家具ショップ操作を停止
- メニュー表示中だけカーソルを表示し、閉じた時にFPS操作へ自動復帰
- メインメニューへ戻る時にSteamロビーとNetcode接続を安全に終了する処理を追加

### 変更ファイル
- 新規：`Assets/_Scripts/UI/EscMenuUI.cs`
- 新規：`Assets/_Scripts/UI/EscMenuUI.cs.meta`
- 変更：`Assets/_Scripts/PlayerMovement.cs`
- 変更：`Assets/_Scripts/PlayerInteract.cs`
- 変更：`Assets/_Scripts/Furniture/FurnitureEditController.cs`
- 変更：`PROGRESS.md`

### 重要な仕様
- ESCメニューはGameRoom読込時に自動生成され、SceneやPrefabへの手配置は不要
- ESCをもう一度押すか「ゲームに戻る」で閉じる
- マルチプレイ同期を止めないため`Time.timeScale`は変更しない
- メニューを開いている本人の入力だけを停止し、他プレイヤーとゲーム内時間は動き続ける
- 「メインメニューへ」はロビー退出・NetworkManager停止後に`MainMenuSteam`を読み込む

### 影響範囲
- プレイヤー移動・視点
- インタラクト
- 家具ショップ
- カーソル制御
- Steamロビー退出
- Netcode切断
- GameRoom UI

### 確認状況
- C#コンパイル：確認済み（エラー0、既存警告19件）
- 新規スクリプトを含む外部ビルド：確認済み
- GameRoomのInputSystem EventSystem：確認済み
- GameRoom読込時のESCメニュー自動生成：Unity Playで確認済み
- メニュー開閉・カーソル表示切替・3ボタン生成：Unity Playで確認済み
- UI Graphic描画登録とCanvasGroup表示切替：Unity Playで確認済み
- HostでのESC表示・ボタン操作：未確認
- ClientでのESC表示・退出処理：未確認
- 画面解像度別レイアウト：未確認

### 未完了・次の作業
- HostとClientでESCを開き、本人の操作だけ止まることを確認する
- 「メインメニューへ」でロビー・接続が正常に終了することを確認する
- 16:9以外の解像度でUIが切れないことを確認する

## 2026/07/28｜8回目

### 今回の変更
- Steam未起動時にゲームが終了していた処理を修正
- Steam初期化失敗・DLL読込失敗を例外終了せず、オフライン状態として継続するよう変更
- 起動後にSteamとの接続が切れた場合も、ゲーム本体を継続してオンライン機能だけ停止する処理を追加
- Steam未利用時はHost／Joinボタンを無効化し、メインメニューに理由を表示
- ロビー表示中にSteam接続が切れた場合のSteam API呼び出しを防止

### 変更ファイル
- 変更：`Assets/_Scripts/Network/SteamManager.cs`
- 変更：`Assets/_Scripts/Network/SteamLobby.cs`
- 変更：`Assets/_Scripts/MainMenuManager.cs`
- 変更：`Assets/_Scripts/LobbyUIManager.cs`
- 変更：`Assets/_Scripts/LOBBY_SETUP_GUIDE.md`
- 変更：`PROGRESS.md`

### 重要な仕様
- Steam未起動でもゲームは終了せず、メインメニューまで起動する
- Steamが利用できない間はSteamロビーのHost／Joinのみ使用不可
- `SteamManager`の`Restart Through Steam`は初期値OFF
- `Restart Through Steam`をONにした場合だけSteam経由の強制再起動を行う
- Steam APIが初期化済みの場合は従来どおりSteamロビー・アバター・P2P通信を使用する

### 影響範囲
- ゲーム起動
- Steam初期化
- メインメニュー
- Steamロビー
- Steam切断時の処理

### 確認状況
- C#コンパイル：確認済み（エラー0、既存警告19件）
- Steam未初期化時のAPIガード：確認済み
- Steam強制再起動の初期値OFF：確認済み
- Steam未起動での実ビルド起動：未確認
- Steam起動中のHost／Client動作：未確認

### 未完了・次の作業
- Steamを完全終了した状態でビルドを起動し、メインメニューが残ることを確認する
- Steam起動中にHost／Joinが従来どおり動くことを確認する
- ロビー中にSteamを終了した場合、ゲームが落ちずエラー表示になることを確認する

## 2026/07/28｜7回目

### 今回の変更
- キャラ移動をミメシス／Gamble With Your Friends風の、重さと弾みがある操作感へ調整
- 地上の加速・減速と空中での操作量を追加し、急発進・急停止する移動を改善
- コヨーテタイムとジャンプ先行入力を追加し、ジャンプの反応を改善
- 歩行・ダッシュ時のカメラ揺れ、左右移動時の傾き、着地時の沈み込みを追加
- ダッシュ時のFOV変化と、しゃがみ時の視点・当たり判定の滑らかな遷移を追加

### 変更ファイル
- 変更：`Assets/_Scripts/PlayerMovement.cs`
- 変更：`Assets/_Prefabs/Player.prefab`
- 変更：`PROGRESS.md`

### 重要な仕様
- 基本操作はWASD、左Shiftダッシュ、Spaceジャンプ、Ctrlしゃがみのまま
- ダッシュは前進入力中のみ発動する
- 持ち物の重量低下と家具の移動速度バフは、新しい加速移動にも引き続き反映する
- カメラ演出の強さ・加速・減速・空中操作量はPlayer PrefabのInspectorから調整できる
- カメラ演出を止めたい場合はPlayerMovementの`Enable Camera Motion`をOFFにする
- プレイヤーの位置同期は既存のOwner Authority NetworkTransformを使用する

### 影響範囲
- プレイヤー移動
- ジャンプ・しゃがみ
- 一人称カメラ
- 持ち物による速度低下
- 家具による移動速度バフ
- マルチプレイ位置同期

### 確認状況
- C#コンパイル：確認済み（エラー0、既存警告19件）
- Player Prefab設定：確認済み
- Unity Console：未確認（Unity MCP接続解除中）
- Host動作：未確認
- Client動作：未確認
- カメラ酔い・操作感：実プレイ未確認

### 未完了・次の作業
- Hostで歩行、ダッシュ、ジャンプ、しゃがみ、着地演出を確認する
- Clientで移動位置と回転がHostへ同期されることを確認する
- カメラ揺れの強さが酔わない範囲か実プレイで調整する

## 2026/07/28｜6回目

### 今回の変更
- 購入した家具へ照準を合わせて`F`で持ち上げられる機能を追加
- 家具を持っている間に`R`で45度回転、`F`で床へ再設置できるよう追加
- 家具の位置・回転・持ち主をServer側で管理し、全Clientへ`NetworkTransform`で同期
- 家具移動中はColliderと家具効果を一時停止し、設置後に再開する処理を追加
- 遠距離からの持ち上げ・移動、他Client名義、不正座標をServer側で拒否
- 家具を持ったClientが退出した場合、家具を自動解放する処理を追加
- 設置時に家具の底面を検出し、床へ自動スナップする処理を追加
- `NetworkFurniture.prefab`を新規作成し、NetworkPrefab登録とGameRoomのDayManager参照を設定
- 家具ネットワーク設定が外れた場合に修復できるEditorメニューを追加
- 家具購入をClient側で即成功表示せず、Serverの購入・生成成功後に結果表示するよう変更
- Clientだけで家具を削除して同期が崩れていた右クリック撤去を廃止
- 家具効果一覧キーをランキングと競合する`Tab`から`O`へ変更
- 本番家具Prefabがカタログへ登録された場合、仮Cubeではなく子モデルとして生成できるよう対応

### 変更ファイル
- 新規：`Assets/_Prefabs/NetworkFurniture.prefab`
- 新規：`Assets/_Prefabs/NetworkFurniture.prefab.meta`
- 新規：`Assets/_Scripts/Editor/FurnitureNetworkInstaller.cs`
- 新規：`Assets/_Scripts/Editor/FurnitureNetworkInstaller.cs.meta`
- 変更：`Assets/DefaultNetworkPrefabs.asset`
- 変更：`Assets/_Scenes/GameRoom.unity`
- 変更：`Assets/_Scripts/DayManager.cs`
- 変更：`Assets/_Scripts/PlayerInteract.cs`
- 変更：`Assets/_Scripts/Furniture/NetworkFurniture.cs`
- 変更：`Assets/_Scripts/Furniture/PlacedFurniture.cs`
- 変更：`Assets/_Scripts/Furniture/FurnitureEditController.cs`
- 変更：`Assets/_Scripts/Furniture/FURNITURE_NETWORK_SETUP.md`
- 変更：`PROGRESS.md`

### 重要な仕様
- 夜に`P`で家具ショップ、数字／ホイールで選択、左クリックで購入する
- 家具へ照準を合わせて`F`で持つ、`R`で45度回転、`F`で設置する
- 家具効果一覧は`O`で表示する
- 家具の持ち上げ・移動・設置はServer側で持ち主と距離を検証する
- 家具移動の送信は20回／秒に制限し、`NetworkTransform`で補間表示する
- 家具の移動中は効果を無効化し、床へ設置後にRoom判定を再開する
- 購入成功表示はServerで残高減算とNetworkObject生成が完了した後だけ出す
- `NetworkFurniture.prefab`は`DefaultNetworkPrefabs`へ登録済み
- GameRoomのDayManagerへ`NetworkFurniture.prefab`を割り当て済み
- 設定修復は`Tools/Roomies/家具ネットワーク設定を修復`から実行できる

### 影響範囲
- 家具ショップ
- 家具購入と共有口座
- 家具の持ち運び・再配置
- 家具ColliderとRoom判定
- 移動速度・毎朝収入の家具効果
- PlayerInteractの`F`・`R`操作
- NetworkPrefab登録
- Host・Clientの家具同期

### 確認状況
- Runtime C#ビルド：確認済み（エラー0、既存警告19件）
- Editor C#ビルド：確認済み（エラー0）
- NetworkFurniture必須コンポーネント：確認済み
- DefaultNetworkPrefabs登録：確認済み
- GameRoomのDayManager参照：確認済み
- Clientだけの旧家具削除処理：0件
- 家具持ち運びRPCと所有者検証：確認済み
- Unity Console：未確認（Unity MCP接続が解除中）
- Host実プレイ：未確認
- Client実プレイ：未確認
- 本番家具モデル：未登録

### 未完了・次の作業
- Hostで家具を購入し、Fで持つ・Rで回す・Fで床へ置くことを確認する
- Clientで家具を移動し、Hostにも同じ位置・回転で表示されることを確認する
- 移動中にColliderと家具効果が止まり、設置後に復帰することを確認する
- 家具を持った状態でClient退出し、家具が再び持てることを確認する
- 本番家具モデルをカタログへ登録して見た目を差し替える

## 2026/07/28｜5回目

### 今回の変更
- 共有口座の全入出金を`SharedMoneyManager`のServer権限APIへ集約
- 全額支払い用の`TrySpend`、残高まで徴収する`SpendUpTo`、入金用の`TryAdd`を追加
- 不正な金額、Client側からの直接変更、残高不足、int上限超過を拒否する処理を追加
- 全取引へ連番、用途、増減額、変更前後の残高を出すServer監査ログを追加
- 家賃、家具、スロット、ブラックジャック、配達、闇バイト、光熱費、家具収入を新APIへ移行
- 罰金・レア箱破損・光熱費で共有口座が0未満にならないよう変更
- スロットと配達で、RPC送信者と指定プレイヤーの所有者が一致しない要求を拒否
- Clientが任意の金額を送ってローカル家具を生成できたフォールバック購入を廃止
- 共有口座への入金が成功した場合だけ、対応する個人収支へ報酬を反映するよう統一

### 変更ファイル
- 変更：`Assets/_Scripts/SharedMoneyManager.cs`
- 変更：`Assets/_Scripts/DayManager.cs`
- 変更：`Assets/_Scripts/Blackjack/BlackjackTable.cs`
- 変更：`Assets/_Scripts/Slot/SlotMachine.cs`
- 変更：`Assets/_Scripts/Delivery/DeliveryButton.cs`
- 変更：`Assets/_Scripts/Delivery/DeliveryItem.cs`
- 変更：`Assets/_Scripts/Smuggling/SmugglingPlayer.cs`
- 変更：`Assets/_Scripts/Night/NightEventManager.cs`
- 変更：`Assets/_Scripts/Furniture/FurnitureEditController.cs`
- 変更：`Assets/_Scripts/Furniture/FurnitureEffectManager.cs`
- 変更：`PROGRESS.md`

### 重要な仕様
- 共有口座の変更はServer側の`TryAdd`、`TrySpend`、`SpendUpTo`だけが行う
- 家賃・家具・BETは全額を払えない場合、残高を一切変更しない
- 逮捕罰金・レア箱破損・光熱費は残高まで徴収し、共有口座の下限を0とする
- 実際に共有口座へ反映できた金額だけを個人収支へ反映する
- Clientから金額を直接指定する共有口座RPCは使用しない
- 配達とスロットは、要求したClient本人の`PlayerEarning`だけを変更できる
- 取引ログは`[Money #連番] 用途 ±金額 変更前 -> 変更後`形式でServer Consoleへ出す

### 影響範囲
- 共有口座と増減UI
- 家賃支払い
- 家具購入・家具収入
- 配達報酬・レア箱破損
- 闇バイト報酬・逮捕罰金
- スロット・ブラックジャック
- 夜イベントの光熱費
- プレイヤー個人収支
- マルチプレイRPC検証

### 確認状況
- C#ビルド：確認済み（エラー0、既存警告19件）
- 旧入出金APIの呼び出し残り：0件
- `SharedMoneyManager`外からの残高直接変更：0件
- 全入出金元の新API移行：確認済み
- 変更ファイルの差分チェック：確認済み
- Unity Console：未確認（Unity MCP接続が解除中）
- Host動作：未確認
- Client動作：未確認
- 同時購入・同時BET：未確認

### 未完了・次の作業
- Hostで各報酬・BET・家賃・罰金を発生させ、取引ログとHUD増減を確認する
- 残高不足の状態で家具・BET・家賃が減算されないことを確認する
- 残高より高い罰金・破損・光熱費で残高が0になり、マイナスにならないことを確認する
- HostとClientから同時購入・同時BETを行い、残高と生成物が一致することを確認する
- Clientから配達とスロットを操作し、本人の個人収支だけが変化することを確認する

## 2026/07/28｜4回目

### 今回の変更
- ブラックジャック画面をDealer側とPlayer側へ上下に大きく分け、カードと合計値を見分けやすく変更
- 各カードを白いカード風の背景、赤・黒のスート色、`[A♠]`形式で表示するよう変更
- 勝ちは緑、負けは赤、引き分けは黄色、Blackjackは金色へ画面全体を切り替える演出を追加
- 勝敗を日本語の大きな結果バナーで表示し、結果が出た瞬間にポンと拡大する演出を追加
- 勝敗結果の表示時間を2.5秒から3.5秒へ延長
- 勝敗の種類をNetworkVariableで同期し、HostとClientで同じ色と結果演出を出すよう変更

### 変更ファイル
- 変更：`Assets/_Scripts/Blackjack/BlackjackTable.cs`
- 変更：`Assets/_Prefabs/BlackjackTable.prefab`
- 変更：`PROGRESS.md`

### 重要な仕様
- 勝敗種別はServer側で決定し、`ResultKind`を全Clientへ同期する
- 通常勝利、Blackjack、敗北、引き分け、残高不足で異なる表示色を使用する
- カード表示はランタイム生成UIのため、PrefabへUIを手作業で追加する必要はない
- 既に配置済みの`BlackjackTable.prefab`にもスクリプト更新が自動反映される

### 影響範囲
- ブラックジャックのカード表示
- ブラックジャックの勝敗表示
- ブラックジャックのマルチプレイ表示同期

### 確認状況
- C#ビルド：確認済み（エラー0）
- 変更ファイルの差分チェック：確認済み
- Unity Console：未確認（Unity MCP接続が解除中）
- 実際のカードレイアウト：未確認
- 勝敗色・バナー拡大演出：未確認
- Host動作：未確認
- Client動作：未確認

### 未完了・次の作業
- Unity Play上でカードの大きさと画面内への収まりを確認する
- 勝ち・負け・引き分け・Blackjackの各色と拡大演出を確認する
- HostとClientで同じ勝敗表示になることを確認する

## 2026/07/28｜3回目

### 今回の変更
- シーンへPrefabを配置するだけで遊べるブラックジャックを追加
- `E`でゲーム開始／HIT、`R`でSTAND、マウスホイールでBET変更できるよう追加
- プレイヤーとDealerのカード、合計値、勝敗、賭け金を表示するワールドUIを自動生成
- 仮のブラックジャック台モデルと差し替え可能なマテリアルを作成
- 賭け金、カード抽選、Dealer処理、勝敗、配当をServer側で処理し、全Clientへ同期
- 勝敗による増減を共有口座とプレイヤー個人収支へ反映

### 変更ファイル
- 新規：`Assets/_Scripts/Blackjack/BlackjackTable.cs`
- 新規：`Assets/_Scripts/Blackjack/SETUP.md`
- 新規：`Assets/_Prefabs/BlackjackTable.prefab`
- 新規：`Assets/_Materials/Blackjack/BlackjackFelt.mat`
- 新規：`Assets/_Materials/Blackjack/BlackjackGold.mat`
- 新規：`Assets/_Materials/Blackjack/BlackjackWood.mat`
- 変更：`Assets/_Scripts/PlayerInteract.cs`
- 変更：`PROGRESS.md`

### 重要な仕様
- `BlackjackTable.prefab`をGameRoomへ配置すれば追加設定なしで動作する
- 1台につき同時に1人がプレイする
- BETは10R、50R、100Rから選択する
- Dealerは17以上になるまでカードを引く
- 通常勝利は賭け金込み2倍、Blackjackは2.5倍、PUSHは賭け金を返す
- Server側でプレイヤー所有者、共有口座残高、ターン所有者を検証する
- Scene配置のNetworkObjectとして同期するため、NetworkPrefabリストへの追加は不要
- 仮モデルを差し替える場合もPrefabルートの`NetworkObject`、`BlackjackTable`、`BoxCollider`は残す

### 影響範囲
- プレイヤーのインタラクト入力
- 共有口座
- プレイヤー個人収支
- ミニゲーム
- マルチプレイ同期

### 確認状況
- C#コンパイル：確認済み
- Unity Console：エラー0件
- Prefabの必須コンポーネント：確認済み
- BET切替（10R→50R）：確認済み
- ワールドUI自動生成：確認済み
- Inspector追加設定不要：確認済み
- Hostでの一連のゲーム進行：未確認
- ClientからのHIT／STANDと表示同期：未確認
- 共有口座・個人収支の実プレイ反映：未確認

### 未完了・次の作業
- `BlackjackTable.prefab`をGameRoomへ配置する
- HostでDEAL、HIT、STAND、勝敗、配当を確認する
- Clientから操作し、HostとClientでカード表示と収支が同期することを確認する
- 必要に応じて仮テーブルモデルを本番モデルへ差し替える

## 2026/07/28｜2回目

### 今回の変更
- デリバリーのレア箱Prefabで、見た目に対して極端に小さかった当たり判定を修正
- レア箱の接地を安定させ、スポーン直後に回転し続ける原因を解消
- 見た目の箱全体へ照準を合わせて持てるように調整

### 変更ファイル
- 変更：`Assets/_Prefabs/rare_Box.prefab`
- 変更：`PROGRESS.md`

### 重要な仕様
- レア箱のBox Colliderは、ルートの0.01スケールを考慮してローカルサイズを設定する
- `CarryableObject`、`Rigidbody`、`DeliveryItem`、ネットワーク設定は既存仕様を維持する

### 影響範囲
- デリバリーのレア箱
- レア箱の持ち上げ判定
- レア箱のスポーン後の物理挙動

### 確認状況
- PrefabのCollider実寸：確認済み（約0.60 × 0.34 × 0.48m）
- `CarryableObject`のCollider・Rigidbody参照：確認済み
- コンパイル：確認済み
- Unity Console：エラー0件
- Host動作：未確認
- Client動作：未確認
- 既存機能：未確認

### 未完了・次の作業
- HostとClientでレア箱を持てることを実プレイ確認
- レア箱がスポーン後に回転し続けないことを実プレイ確認

## 2026/07/28｜1回目

### 今回の変更
- 3日目の夜終了後、全プレイヤーへ家賃支払いフェーズを全画面表示する機能を追加
- 今日の収支表示後に、請求額・共有口座残高・引き落とし進捗を表示する流れへ変更
- 支払い可能時は「支払い完了！」と支払い後残高を表示してから1日目の朝へ進むよう変更
- 残高不足時は、赤い点滅・カードの横揺れ・「残高が足りない…！」の拒否エフェクトを再生するよう追加
- 拒否エフェクト後に全画面で大きく「失敗！！」を表示し、その後に既存のゲームオーバーへ進むよう変更
- 家賃値上げ分を含む実際の請求額を演出へ反映

### 変更ファイル
- 新規：`Assets/_Scripts/RentPaymentUI.cs`
- 新規：`Assets/_Scripts/RentPaymentUI.cs.meta`
- 変更：`Assets/_Scripts/DayManager.cs`
- 変更：`PROGRESS.md`

### 重要な仕様
- 家賃支払いフェーズは3日目の夜終了時だけ実行する
- 表示順は「今日の収支」→「家賃支払いフェーズ」→成功なら「1日目の朝」
- 支払い成功時の残高減算と支払い可否判定はServer側で行う
- 家賃画面の表示はClientRpcでHostと全Clientへ同期する
- 残高不足時は減算せず、拒否エフェクトと「失敗！！」を最後まで表示してからゲームオーバーにする
- UIはランタイム生成のためScene、Prefab、Inspectorへの追加設定は不要

### 影響範囲
- 3日サイクルの終了処理
- 家賃支払い・共有口座残高
- 今日の収支表示から翌朝への遷移
- ゲームオーバー処理
- Host・Clientの全画面UI同期

### 確認状況
- 家賃支払い全画面UIのランタイム生成：Unity Play上で確認済み
- 支払い成功表示（請求500・残高900→400）：Unity Play上で確認済み
- 残高不足表示（請求500・残高120）：Unity Play上で確認済み
- 赤い拒否表示から「失敗！！」への切り替え：Unity Play上で確認済み
- C#スクリプト検証：確認済み（今回のエラー0）
- Unity Console：確認済み（停止状態でエラー0）
- 3日目終了からの実際のServer進行：未確認
- Clientでの家賃画面同期：未確認

### 未完了・次の作業
- Hostで3日目の夜を終了し、収支→家賃→翌朝の順に進むことを確認する
- 残高不足時に「失敗！！」後でゲームオーバーになることを確認する
- Clientにも同じタイミング・内容で家賃画面が表示されることを確認する

---

## 2026/07/27｜2回目

### 今回の変更
- 左上の共有口座が増減したとき、変化額を視覚表示する機能を追加
- 増加時は緑色の角丸表示で「+¥金額」、減少時は赤色の角丸表示で「-¥金額」を表示
- 増減表示が共有口座カードの右側へポンと現れ、上へ浮きながら約1.65秒で消えるアニメーションを追加
- NetworkVariableの残高変更イベントから表示するため、配達報酬・闇バイト・スロット・家具・家賃など全ての共有口座増減へ対応
- 連続して残高が変化した場合も、変化ごとに個別表示するよう対応

### 変更ファイル
- 変更：`Assets/_Scripts/SharedMoneyManager.cs`
- 変更：`Assets/_Scripts/UI/HudThemer.cs`
- 変更：`PROGRESS.md`

### 重要な仕様
- 増減額は共有口座のNetworkVariableの旧値と新値の差から算出する
- Hostだけでなく、残高同期を受けた各Clientでも同じ増減表示を生成する
- 初期残高の表示時や差額0の場合は増減表示を出さない
- 表示は入力を遮らず、ゲーム時間停止中でもアニメーションする
- Scene、Prefab、Inspectorへの追加設定は不要

### 影響範囲
- 共有口座HUD
- 共有口座のNetworkVariable同期
- 配達・闇バイト・スロット・家具・家賃など共有口座を変更する全機能

### 確認状況
- 緑色の`+¥250`表示生成：Unity Play上で確認済み
- 赤色の`-¥50`表示生成：Unity Play上で確認済み
- 増加・減少の連続表示：Unity Play上で確認済み
- 上昇・フェードアウトアニメーション：Unity Play上で確認済み
- C#スクリプト検証：確認済み（今回のエラー0）
- Unity Console：確認済み（停止状態でエラー0）
- Hostの実際の報酬・支払いからの表示：未確認
- ClientのNetworkVariable同期からの表示：未確認

### 未完了・次の作業
- Hostで配達報酬などを受け取り、実際の共有口座増加表示を確認する
- 支払い・罰金で共有口座減少表示を確認する
- Clientでも同じ増減額が表示されることを確認する

---

## 2026/07/27｜1回目

### 今回の変更
- ゲーム開始前のルール説明画面をいったん削除
- 10秒カウントダウン、開始中表示、説明画面内の開始・戻るボタンを削除
- `LobbyUIManager`を説明画面追加前の状態へ戻し、ロビーの「ゲーム開始」から直接`SteamLobby.StartGame()`を呼ぶよう復元
- 説明画面対応で追加したHost開始中・失敗再試行処理を`SteamLobby`から削除し、変更前のHost開始フローへ復元

### 変更ファイル
- 削除：`Assets/_Scripts/UI/GameRulesPopup.cs`
- 削除：`Assets/_Scripts/UI/GameRulesPopup.cs.meta`
- 復元：`Assets/_Scripts/LobbyUIManager.cs`
- 復元：`Assets/_Scripts/Network/SteamLobby.cs`
- 変更：`PROGRESS.md`

### 重要な仕様
- ロビーの「ゲーム開始」を押すと説明画面を挟まず、直接既存のHost開始処理を実行する
- Host開始、GameRoom読み込み、Clientへの開始通知は説明機能追加前の仕様へ戻す
- Scene、Prefab、Inspectorの追加設定は不要

### 影響範囲
- MainMenuSteamのゲーム開始操作
- Steam Host開始処理
- Host・ClientのGameRoom遷移

### 確認状況
- `LobbyUIManager.cs`の説明追加前コードへの復元：確認済み
- `SteamLobby.cs`の説明追加前コードへの復元：確認済み
- C#スクリプト検証：確認済み（エラー0）
- Unity Console：確認済み（停止状態でエラー0）
- 実際のSteam HostからGameRoomへの遷移：未確認
- Clientの同期遷移：未確認

### 未完了・次の作業
- Steam Hostロビーで「ゲーム開始」を押し、GameRoomへ遷移することを確認する
- ClientもGameRoomへ同期遷移することを確認する

---

## 2026/07/26｜6回目

### 今回の変更
- ルール画面のスタートを押すとホスト開始画面へ戻って見える問題を修正
- スタート後はルール画面を閉じず、「ゲームを開始中…」表示のままSteamリレー準備とGameRoom遷移を待つよう変更
- Host開始処理の多重実行を防ぐガードを追加
- Host開始要求を受けた時点でBusy状態にし、ロビーのStartButtonが再び有効化されないよう変更
- NetworkManager・SteamTransport・Host起動に失敗した場合、理由を表示して「もう一度スタート」から再試行できる処理を追加
- Host開始要求、ルール画面からの開始、開始失敗理由の診断ログを追加

### 変更ファイル
- 変更：`Assets/_Scripts/UI/GameRulesPopup.cs`
- 変更：`Assets/_Scripts/LobbyUIManager.cs`
- 変更：`Assets/_Scripts/Network/SteamLobby.cs`
- 変更：`PROGRESS.md`

### 重要な仕様
- 「よーし、スタート！」後はルール画面を開始中表示として維持し、GameRoomのScene読み込みで自動的に破棄する
- 開始処理中は開始・戻るボタンとEscを無効化する
- Host開始に失敗した場合だけ、開始ボタンと戻るボタンを再有効化する
- Steamリレー待機中もStartButtonを再表示・再有効化しない
- 既存のHost開始後のGameRoom読み込みとClient通知順序は変更しない

### 影響範囲
- ゲーム開始前ルール画面
- Steam Host開始処理
- ロビー待機画面の開始中表示
- Host・ClientのGameRoom遷移

### 確認状況
- 開始クリック直後のゲーム開始コールバック実行：Unity Play上で確認済み
- 開始後にルール画面が閉じず残ること：Unity Play上で確認済み
- 「ゲームを開始中…」表示とボタン無効化：Unity Play上で確認済み
- 開始失敗後の「もう一度スタート」再有効化：Unity Play上で確認済み
- C#スクリプト検証：確認済み（今回のエラー0）
- Unity Console：確認済み（停止状態でエラー0）
- 実際のSteam HostからGameRoomへの遷移：未確認
- ClientのGameRoom同期遷移：未確認

### 未完了・次の作業
- Steam Hostロビーから開始し、「ゲームを開始中…」後にGameRoomへ遷移することを確認する
- ClientもGameRoomへ同期遷移することを確認する
- 遷移しない場合は追加した`[SteamLobby] Host開始...`ログで停止箇所を確認する

---

## 2026/07/26｜5回目

### 今回の変更
- 10秒カウントダウン中でも「よーし、スタート！」を押せるよう変更
- カウントダウンを開始制限ではなく、説明時間の目安表示へ変更
- カウント表示を「説明はあと○秒」、完了後を「説明おわり！」へ変更
- スタートを押してもルール画面が閉じるだけでロビーへ戻る問題を修正
- ゲーム開始コールバックを閉じるアニメーション完了後ではなく、クリックした瞬間に実行するよう変更

### 変更ファイル
- 変更：`Assets/_Scripts/UI/GameRulesPopup.cs`
- 変更：`PROGRESS.md`

### 重要な仕様
- 開始ボタンはルール画面の表示直後から使用できる
- 10秒カウントダウンは画面上で継続するが、ゲーム開始を妨げない
- 開始クリック時は、ルール画面の終了アニメーションより先に既存の`StartGameAfterRules`を実行する
- 「まだ待って！」とEscはゲームを開始せずルール画面だけ閉じる
- Scene、Prefab、Inspectorへの追加設定は不要

### 影響範囲
- ゲーム開始前ルール画面
- ホストのゲーム開始処理
- SteamロビーからGameRoomへの開始フロー

### 確認状況
- 表示直後の開始ボタン有効化：Unity Play上で確認済み
- 表示直後の「よーし、スタート！」表示：Unity Play上で確認済み
- 開始クリックと同フレームでのゲーム開始コールバック実行：Unity Play上で確認済み
- C#スクリプト検証：確認済み（今回のエラー0）
- Unity Console：確認済み（停止状態でエラー0）
- 実際のSteam HostロビーからGameRoomへの遷移：未確認
- Clientの同期遷移：未確認

### 未完了・次の作業
- Steam Hostロビーで開始ボタンを押し、GameRoomへ遷移することを確認する
- ClientもGameRoomへ同期遷移することを確認する

---

## 2026/07/26｜4回目

### 今回の変更
- ゲーム開始ルール画面へ10秒のカウントダウンを追加
- カウントダウン中は開始ボタンを無効化し、「あと○秒」と残り時間を表示するよう変更
- 上部のピンク見出しにも「スタートまで○秒」を表示するよう変更
- 10秒経過後、見出しを「スタートできます！」、開始ボタンを「よーし、スタート！」へ切り替えてクリック可能にする処理を追加
- 無効中の開始処理がコード経由で誤実行されないよう確認処理を追加

### 変更ファイル
- 変更：`Assets/_Scripts/UI/GameRulesPopup.cs`
- 変更：`PROGRESS.md`

### 重要な仕様
- カウントダウンはゲーム時間停止の影響を受けない実時間で10秒進む
- 「まだ待って！」とEscはカウントダウン中も使用できる
- ゲーム開始は10秒経過後の有効な開始ボタンからのみ実行する
- Scene、Prefab、Inspectorへの追加設定は不要

### 影響範囲
- ゲーム開始前ルール画面
- ホストのゲーム開始タイミング

### 確認状況
- 表示直後の開始ボタン無効化：Unity Play上で確認済み
- 表示直後の「あと10秒」表示：Unity Play上で確認済み
- 10秒経過後の有効化処理：コード確認済み
- C#スクリプト検証：確認済み（今回のエラー0）
- Unity Console：確認済み（停止状態でエラー0）
- 実際のSteam Hostロビーで10秒待機後のクリック：未確認
- ClientのGameRoom同期遷移：未確認

### 未完了・次の作業
- Steam Hostロビーで10秒カウントダウン完了後に開始ボタンが押せることを確認する
- Host・ClientがGameRoomへ同期遷移することを確認する

---

## 2026/07/26｜3回目

### 今回の変更
- ゲーム開始ルール画面からWASD・Shift・Space・E・Fの操作説明を削除
- 操作説明を削除して空いた領域へ3つのルールカードを少し下げ、画面全体の余白バランスを調整

### 変更ファイル
- 変更：`Assets/_Scripts/UI/GameRulesPopup.cs`
- 変更：`PROGRESS.md`

### 重要な仕様
- 開始前画面には昼のバイト、夜のハプニング、3日ごとの家賃だけを表示する
- 「まだ待って！」と「よーし、スタート！」の操作は変更しない
- 解像度に応じた自動縮小と文字切れ防止処理は維持する
- Scene、Prefab、Inspectorへの追加設定は不要

### 影響範囲
- ゲーム開始前ルール画面の表示内容とレイアウト

### 確認状況
- C#スクリプト検証：確認済み（今回のエラー0）
- Unity Console：確認済み（停止状態でエラー0）
- 操作説明UIのコード削除：確認済み
- 実際のSteam Host・Clientロビー：未確認

### 未完了・次の作業
- Steam Hostロビーでルール画面の最終レイアウトを確認する

---

## 2026/07/26｜2回目

### 今回の変更
- ゲーム開始ルール画面で一部UI・文字が切れる問題を修正
- 上部のピンク見出し内テキストを背景全体へ正しく広げ、文字サイズを自動調整するよう変更
- 3つのルール本文が白いカードの下へ25pxはみ出していた配置を修正
- ルール本文の文字サイズを枠内で自動調整し、改行内容が増えても切れにくく変更
- GameViewの解像度・縦横比が変わったとき、画面端に70px相当の安全枠を残してルールカード全体を自動縮小する処理を追加
- 表示・終了アニメーションにも自動縮小率を反映するよう変更

### 変更ファイル
- 変更：`Assets/_Scripts/UI/GameRulesPopup.cs`
- 変更：`PROGRESS.md`

### 重要な仕様
- ルール画面の基準サイズとデザインは維持し、画面へ収まらない場合だけ全体を縮小する
- 文字の自動調整は上部見出しと3つのルール本文に適用する
- 解像度変更は表示中にも検出し、その場で収まる大きさへ更新する
- Scene、Prefab、Inspectorへの追加設定は不要

### 影響範囲
- ゲーム開始前ルール画面
- 小さいGameView・異なるアスペクト比でのUI表示
- ルール画面の開始・終了アニメーション

### 確認状況
- 修正前の上部見出し文字オーバーフロー：Unity上で再現済み
- 修正前のルール本文のカード外はみ出し：座標確認済み
- 640×480 GameViewで全TMPテキストのオーバーフローなし：確認済み
- ルール画面の自動縮小率適用：確認済み
- C#スクリプト検証：確認済み（今回のエラー0）
- Unity Console：確認済み（停止状態でエラー0）
- 実際のSteam Host・Clientロビー：未確認

### 未完了・次の作業
- Steam Hostロビーでルール画面を開き、使用中のGameView解像度で見た目を最終確認する
- Host・Clientが「よーし、スタート！」後にGameRoomへ同期遷移することを確認する

---

## 2026/07/26｜1回目

### 今回の変更
- Steamロビーの「ゲーム開始」を押したとき、すぐ開始せずルール確認画面を表示するよう変更
- 明るいクリーム色のカード、カラフルな3つのルールカード、紙吹雪風の飾りを使ったポップでコミカルなデザインを追加
- 昼のバイト、夜のハプニング、3日ごとの家賃500R、基本操作を開始前に確認できるよう追加
- 「よーし、スタート！」で既存のゲーム開始処理を実行し、「まだ待って！」またはEscでロビーへ戻れるよう追加
- ルール画面の表示・アニメーション・UI一式をランタイム生成し、SceneやInspectorへの追加設定を不要にした

### 変更ファイル
- 新規：`Assets/_Scripts/UI/GameRulesPopup.cs`
- 新規：`Assets/_Scripts/UI/GameRulesPopup.cs.meta`
- 変更：`Assets/_Scripts/LobbyUIManager.cs`
- 変更：`PROGRESS.md`

### 重要な仕様
- ルール画面はホスト専用の既存StartButtonから表示する
- ルール画面で開始を確定するまでは`SteamLobby.StartGame()`を呼ばない
- 開始確定後は既存のHost開始・Client通知・GameRoom遷移処理をそのまま使用する
- ルール画面は最前面Canvasとして生成し、表示中は背面のロビーUI操作を遮断する
- ロビー退出時は開いているルール画面も閉じる
- Scene、Prefab、Inspectorへの新規登録は不要

### 影響範囲
- MainMenuSteamのSteamロビー待機画面
- ホストのゲーム開始操作
- ゲーム開始前のルール説明UI
- HostからClientへの既存ゲーム開始フロー

### 確認状況
- Unity MCP接続：確認済み
- C#スクリプト検証：確認済み（今回のエラー0）
- Unity Console：確認済み（停止状態でエラー0）
- MainMenuSteamでのルールUI生成：確認済み
- 最前面Canvas・ルールカード・開始ボタンのランタイム生成：確認済み
- 確定ボタンから既存開始処理への接続：コード確認済み
- 実際のSteam Hostロビーからの表示・開始：未確認
- ClientのGameRoom同期遷移：未確認
- 解像度ごとのGameView見た目：未確認

### 未完了・次の作業
- Steam Hostロビーで「ゲーム開始」を押し、ルール画面が表示されることを確認する
- 「まだ待って！」とEscでロビーに戻れることを確認する
- 「よーし、スタート！」でHostとClientがGameRoomへ移動することを確認する
- 実際のGameViewで文字切れやレイアウト崩れがないことを確認する

---

## 2026/07/21｜11回目

### 今回の変更
- Codexから現在開いているRoomies_saveのUnity Editorへ接続するプロジェクト専用MCP設定を追加
- 誤ったHTTP接続先`127.0.0.1:8080/mcp`のグローバルUnityMCPを、このプロジェクト内では無効化
- Unity AI Assistant Relayをstdio MCPとして起動し、`--project-path`でRoomies_saveを指定
- Unity Editor起動時にMCP Bridgeを自動起動するEditorスクリプトを追加
- Bridgeを手動再起動できる`Tools > Codex > Start Unity MCP`メニューとF12ショートカットを追加
- 終了済みUnity PID 8416の古いMCP接続記録を一時フォルダへ退避

### 変更ファイル
- 新規：`.codex/config.toml`
- 新規：`Assets/_Scripts/Editor.meta`
- 新規：`Assets/_Scripts/Editor/UnityMcpAutoStart.cs`
- 新規：`Assets/_Scripts/Editor/UnityMcpAutoStart.cs.meta`
- 変更：`PROGRESS.md`

### 重要な仕様
- Unity MCPは`C:\Users\yuse2\.unity\relay\relay_win.exe`を使用する
- 接続対象は`D:\Bonchan\Roomies_save`を開いているUnity Editorに限定する
- Unityが開いていない場合もCodexを起動できるよう、MCPサーバーは必須扱いにしない
- Unity Bridgeはプロジェクトを開いたときに自動起動し、必要ならF12で再起動できる
- 初回の直接接続はUnity側で接続許可が必要
- 新しいMCP設定をCodexのツール一覧へ反映するにはCodexアプリの再起動が必要

### 影響範囲
- Codexのプロジェクト別MCP設定
- Unity Editorの起動時処理
- Unity AI Assistant MCP Bridge
- UnityのScene・Hierarchy・Inspector・Console操作

### 確認状況
- Unity AI RelayのMCP初期化：確認済み
- Roomies_saveのUnity PID 28040への名前付きパイプ接続：確認済み
- Unity MCPツール検出：確認済み
- Unity側Editorスクリプトのコンパイル：確認済み（エラーなし）
- Unity Bridgeの待受パイプ生成：確認済み
- Codex再起動後のUnity MCPツール表示：未確認
- CodexからのUnityツール実行：未確認

### 未完了・次の作業
- Codexアプリを再起動し、このプロジェクトのタスクを開き直す
- Unityに接続許可が表示された場合は`Allow`を選択する
- 再開後、Unity Console読取などの安全な操作でMCP接続を最終確認する

---

## 2026/07/21｜10回目

### 今回の変更
- 警察がプレイヤーへ気づいていない巡回中のランダム警戒行動を追加
- Point 1〜2往復中に、左右確認・後方確認・短い引き返し・巡回継続をランダム抽選する処理を追加
- Point到着時に必ず左右を確認する処理を追加
- 警戒行動中も懐中電灯の向きで紙袋所持者を発見できるよう対応
- 警察ごとに巡回速度と警戒行動のタイミングが変化するよう対応
- 警戒行動の時間・角度・巡回速度幅をInspectorから調整できるよう設定を追加

### 変更ファイル
- 変更：`Assets/_Scripts/Smuggling/SmugglingPolicePatrol.cs`
- 変更：`Assets/_Prefabs/Smuggling/Police_Placeholder.prefab`
- 変更：`Assets/_Scripts/Smuggling/SETUP.md`
- 変更：`PROGRESS.md`

### 重要な仕様
- Point 1〜2を往復する既存の巡回経路は維持する
- 3〜6秒ごとの抽選は、巡回継続65％、左右確認20％、後方確認10％、短い引き返し5％
- Point到着時は抽選とは別に左右確認を行う
- 警戒行動と発見判定はServer側で実行し、警察本体の回転をNetworkTransformで同期する
- 発見距離、視野角、追跡速度、逮捕判定の既存値は変更しない

### 影響範囲
- 警察AIの未発見時巡回
- 懐中電灯の向きと発見判定
- Host／Clientの警察表示同期
- 運び屋バイトの難易度
- 警察PrefabのInspector設定

### 確認状況
- C#コンパイル：確認済み（エラー0、既存警告19件）
- 警察Prefabへの初期値登録：確認済み
- Hostでのランダム警戒行動：未確認
- Clientでの警察回転同期：未確認
- 警戒行動中の発見・追跡・逮捕：未確認
- 既存のPoint 1〜2往復：変更後は未確認

### 未完了・次の作業
- Hostで左右確認・後方確認・短い引き返しが発生することを確認する
- 警戒行動中に懐中電灯へ入ると追跡が始まることを確認する
- Clientから警察の警戒回転が同じように見えることを確認する
- Point 1〜2往復と接触逮捕が維持されていることを確認する

---

## 2026/07/21｜9回目

### 今回の変更
- ユーザーの実機確認結果を進捗へ反映
- Hostで夜に渡し人・売人が継続表示されることを確認済みに更新
- Hostで紙袋所持中に警察へ接触すると逮捕されることを確認済みに更新
- Clientで夜間表示、紙袋所持、警察接触逮捕が動作することを確認済みに更新
- 警察ドアップ、暗転、500R減算、牢屋移送が動作することを確認済みに更新
- 翌朝の牢屋労働と釈放が動作することを確認済みに更新
- 闇バイト「運び屋」一式を`main`へコミットし、`origin/main`へpush

### 変更ファイル
- 変更：`PROGRESS.md`

### 重要な仕様
- 渡し人と売人は夜だけ表示され、夜の間は消えずに継続表示される
- 紙袋所持中に活動中の警察へ接触すると、Server側判定で逮捕される
- 実装コミットは`5884725 feat: 闇バイト運び屋を追加`

### 影響範囲
- 進捗記録
- 運び屋バイトの確認状況
- Gitの`main`ブランチ

### 確認状況
- Hostでの渡し人・売人の夜間継続表示：確認済み
- Hostでの警察接触逮捕：確認済み
- Clientでの夜間表示・紙袋所持・警察接触逮捕：確認済み
- 警察ドアップ・暗転：確認済み
- 500R罰金・牢屋移送：確認済み
- 翌朝の牢屋労働・釈放：確認済み
- C#コンパイル：確認済み（エラー0、既存警告19件）
- `origin/main`へのpush：確認済み（`5884725`）

### 未完了・次の作業
- 闇バイト「運び屋」の現仕様に未完了項目なし
- 本番Prefab／FBXへの差し替えは、素材確定後に行う

---

## 2026/07/21｜8回目

### 今回の変更
- 警察へ接触しても逮捕されない問題を修正
- Rigidbodyを持たない警察とCharacterControllerの組み合わせでも判定できる、Server側Collider接触チェックを追加
- 追跡中だけでなく、紙袋所持中に活動中の警察へ直接触れた場合も逮捕されるよう変更
- 接触逮捕時の診断ログを追加

### 変更ファイル
- 変更：`Assets/_Scripts/Smuggling/SmugglingPolicePatrol.cs`

### 重要な仕様
- 逮捕判定はServer側で行う
- 紙袋を所持しているプレイヤーと活動中の警察のCollider範囲が接触すると逮捕する
- 警察が非活動、昼、またはプレイヤーが紙袋を持っていない場合は接触しても逮捕しない

### 影響範囲
- 警察AI
- 運び屋バイトの逮捕判定
- Host／Clientのプレイヤー状態
- 罰金・牢屋移送・逮捕演出

### 確認状況
- C#コンパイル：確認済み（エラー0、既存警告19件）
- Collider構成：確認済み（警察CapsuleCollider、プレイヤーCharacterController）
- Hostでの接触逮捕：未確認
- Clientでの接触逮捕：未確認
- 罰金・牢屋移送・翌朝の労働：未確認

### 未完了・次の作業
- Playを再起動してHostで紙袋を受け取り、活動中の警察へ接触して逮捕されることを確認する
- 警察ドアップ、暗転、500R減算、牢屋移送を確認する
- Client側でも同じ接触逮捕と演出を確認する

---

## 2026/07/21｜7回目

### 今回の変更
- 夜に渡し人・売人が一瞬だけ表示されて消える原因を特定
- `GameRoom`の`DayText`へ誤って付いていた2個目の`DayManager`を削除
- `DayManager`が重複している場合や`NetworkObject`なしで誤配置された場合に、そのコンポーネントを無効化する防止処理を追加

### 変更ファイル
- 変更：`Assets/_Scenes/GameRoom.unity`
- 変更：`Assets/_Scripts/DayManager.cs`

### 重要な仕様
- `DayManager`は`NetworkObject`と同じGameObjectに1個だけ配置する
- 昼夜判定には正規の`DayManager`だけを使用する
- UIの`DayText`には`DayManager`を配置しない

### 影響範囲
- 昼夜切り替え
- 渡し人・売人の夜間表示
- 運び屋バイト
- 昼夜状態を参照する既存機能

### 確認状況
- `GameRoom`内の`DayManager`が1個だけであること：確認済み
- C#コンパイル：確認済み（エラー0、既存警告19件）
- Hostでの継続表示：未確認
- Client表示：未確認
- 既存機能：未確認

### 未完了・次の作業
- Playを停止してUnityの再コンパイル完了後、Hostを起動する
- 夜に渡し人・売人が消えずに継続表示されることを確認する
- 渡し人へEで話しかけ、紙袋を受け取れることを確認する
- Client側でも夜間表示とインタラクトを確認する

---

## 2026/07/21｜6回目

### 今回の変更
- Hostログから、夜のままなのに仮モデルが一瞬で消えることを確認
- 原因候補となった実行時Unlitシェーダー差し替えを運び屋NPCの表示経路から除去
- `CreatePrimitive`のRender Pipeline対応済み標準材質をそのまま利用し、色だけ変更する方式へ修正
- 仮NPCごとに専用Point Lightを生成して夜間の視認性を確保

### 変更ファイル
- 変更：`Assets/_Scripts/Smuggling/SmugglingContact.cs`

### 重要な仕様
- 仮NPCの描画シェーダーは実行時に別シェーダーへ置き換えない
- 渡し人・売人の仮モデルは専用ライトで照らす
- 昼夜処理は夜のまま維持されており、今回の問題は描画材質側として扱う

### 影響範囲
- 渡し人・売人の仮モデル描画
- 夜間照明

### 確認状況
- Hostの夜状態維持：ログで確認済み
- `active=false`が呼ばれていないこと：確認済み
- C#コンパイル：確認済み（エラー0）
- 標準材質＋専用ライトでの実画面表示：未確認
- Client表示：未確認

### 未完了・次の作業
- Playを再起動し、夜に仮NPCが継続表示されることを確認する
- 継続表示後、Eインタラクトと紙袋受け取りを確認する
- Client側でも継続表示を確認する

---

## 2026/07/21｜5回目

### 今回の変更
- 配置座標はユーザー指定を正として、高さの自動変更を行わない方針へ修正
- 既存Prefab内の描画階層に依存せず、夜にNPCルート直下へ仮人型を生成する最終フォールバックを追加
- 渡し人は水色、売人はオレンジ色のUnlit仮モデルとして夜に表示する処理を追加
- Inspectorへ本番モデルを設定した場合は、実行時フォールバックを生成しないよう対応

### 変更ファイル
- 変更：`Assets/_Scripts/Smuggling/SmugglingAppearance.cs`
- 変更：`Assets/_Scripts/Smuggling/SmugglingContact.cs`

### 重要な仕様
- ユーザーが配置したTransform座標は実行時に変更しない
- 本番モデル未設定時は、Prefab内のRenderer状態に関係なく仮人型を実行時生成する
- 本番Prefab／FBX設定後は`SmugglingAppearance`側のモデルだけを使用する

### 影響範囲
- 渡し人・売人の仮表示
- 本番モデル差し替え
- 夜間表示

### 確認状況
- 添付Hostログの夜判定：確認済み
- 渡し人・売人の検出とRenderer有効化：確認済み
- C#コンパイル：確認済み（エラー0）
- 実行時フォールバックの画面表示：未確認
- Client表示：未確認
- 既存機能：未確認

### 未完了・次の作業
- Hostで夜にして、水色の渡し人とオレンジ色の売人が表示されることを確認する
- 表示後、渡し人へEでインタラクトできることを確認する
- Clientでも同じ位置・時間帯で表示されることを確認する

---

## 2026/07/21｜4回目

### 今回の変更
- 新しいHostログから、夜判定と渡し人・売人2体の有効化が正常に実行されていることを確認
- 仮モデルのLit材質が夜間照明で暗く見える可能性へ対処
- 本番モデル未設定時のみ、仮モデルを夜でも見えるUnlit材質へ実行時変換する処理を追加
- 夜表示時に子Rendererを明示的に有効化する処理を追加
- NPCごとのRenderer数とワールド座標を診断ログへ追加

### 変更ファイル
- 変更：`Assets/_Scripts/Smuggling/SmugglingAppearance.cs`
- 変更：`Assets/_Scripts/Smuggling/SmugglingContact.cs`

### 重要な仕様
- Unlit材質への変換は仮モデルだけに適用し、Inspectorで設定した本番Prefab／FBXの材質には適用しない
- 夜表示ログには`renderers`と`position`を出力する

### 影響範囲
- 渡し人・売人の仮モデル表示
- 夜間の視認性
- 運び屋バイトの診断ログ

### 確認状況
- Hostの夜判定：確認済み
- 渡し人・売人の検出数：確認済み（2体）
- `VisualRoot`有効化命令：確認済み
- C#コンパイル：確認済み（エラー0）
- Unlit化後の実画面表示：未確認
- Client表示：未確認
- 本番モデル差し替え：未確認

### 未完了・次の作業
- Hostで夜へ切り替え、仮モデルが明るく表示されることを確認する
- 表示されない場合は新ログの`renderers`数と`position`を確認し、配置座標・遮蔽物を調査する
- 表示確認後、渡し人へのE操作と紙袋受け取りを確認する

---

## 2026/07/21｜3回目

### 今回の変更
- 添付されたHost実行ログを確認し、運び屋NPCの例外が出ていないことを確認
- `DayManager`から渡し人・売人へ昼夜状態を直接適用する処理を追加
- シーン内の非表示オブジェクトも含めて`SmugglingContact`を検索し、夜に確実に表示する処理へ変更
- 時間帯と検出したNPC数を確認する診断ログを追加

### 変更ファイル
- 変更：`Assets/_Scripts/DayManager.cs`
- 変更：`Assets/_Scripts/Smuggling/SmugglingContact.cs`

### 重要な仕様
- 運び屋NPCの表示切り替えは`DayManager.OnTimeChanged`から直接実行する
- `DayManager`起動時にも現在の時間帯を運び屋NPCへ適用する
- Consoleへ`isNight`と検出した`contacts`数を出力する

### 影響範囲
- 昼夜切り替え
- 渡し人・売人の表示と当たり判定
- 運び屋バイト

### 確認状況
- 添付されたHostログ：確認済み（運び屋関連の例外なし）
- GameRoomの渡し人・売人Prefab配置：確認済み
- C#コンパイル：確認済み（エラー0）
- 修正後のHost表示：未確認
- Client表示：未確認
- 既存機能：未確認

### 未完了・次の作業
- Hostで夜へ切り替え、Consoleの`[Smuggling] DayManagerが時間帯を適用: isNight=True, contacts=2`を確認する
- `contacts=0`の場合はロードされているGameRoomと配置シーンの一致を調査する
- `contacts=2`でも見えない場合は各Prefabの`VisualRoot`とRenderer状態を調査する

---

## 2026/07/21｜2回目

### 今回の変更
- 夜になっても渡し人・売人が再表示されない問題へ対処
- 昼夜イベントを取り逃した場合でも、現在の`DayManager.IsNight`からNPC表示を毎フレーム復元する処理を追加
- 警察も現在の昼夜状態をServer側で再確認し、夜の活動メンバー選出を復元する処理を追加
- 夜用NPCが表示されたことを確認できる診断ログを追加

### 変更ファイル
- 変更：`Assets/_Scripts/Smuggling/SmugglingContact.cs`
- 変更：`Assets/_Scripts/Smuggling/SmugglingPolicePatrol.cs`

### 重要な仕様
- 渡し人・売人の表示は昼夜イベント通知だけに依存せず、`DayManager.IsNight`の現在値を正として復元する
- 警察の夜間有効化と1〜2体の選出はServer側で行う
- 夜に渡し人・売人が有効化されるとConsoleへ`[Smuggling] ... を夜用NPCとして表示しました`と出力する

### 影響範囲
- 渡し人・売人の表示
- 警察の夜間有効化
- 昼夜切り替え
- マルチプレイ同期

### 確認状況
- Prefab参照設定：確認済み
- GameRoomへの渡し人・売人配置：確認済み
- C#コンパイル：確認済み（エラー0）
- Hostでの再表示：修正後は未確認
- Client動作：未確認
- 既存機能：未確認

### 未完了・次の作業
- Unityのコンパイル完了後、Hostで朝から夜へ切り替えて渡し人・売人の表示を再確認する
- 表示されない場合はConsoleの`[Smuggling]`ログとHierarchy上の`VisualRoot`有効状態を確認する
- 警察を配置後、夜に1〜2体が表示・巡回することを確認する

---

## 2026/07/21｜1回目

### 今回の変更
- 夜限定の闇バイト「運び屋」の進行処理を追加
- 渡し人から紙袋を受け取り、売人へ渡して500Rを得る処理を追加
- 紙袋の中身をServer側で抽選し、成功後に本人へ表示する処理を追加
- 警察のPoint 1／Point 2巡回、懐中電灯の視界判定、追跡・逃走・逮捕処理を追加
- 逮捕時の警察ドアップ・暗転、500R罰金、牢屋移送を追加
- 翌朝に作業台をEで10回操作して釈放される仮の牢屋労働を追加
- 渡し人、売人、警察、紙袋、牢屋作業台、牢屋地点の仮Prefab生成ツールを追加
- `PlayerInteract`、`PlayerMovement`、`PlayerSpawnSync`を運び屋状態へ対応
- `Player.prefab`へ`SmugglingPlayer`を追加

### 変更ファイル
- 新規：`Assets/_Scripts/Smuggling/SmugglingInteractable.cs`
- 新規：`Assets/_Scripts/Smuggling/SmugglingContact.cs`
- 新規：`Assets/_Scripts/Smuggling/SmugglingPlayer.cs`
- 新規：`Assets/_Scripts/Smuggling/SmugglingPolicePatrol.cs`
- 新規：`Assets/_Scripts/Smuggling/SmugglingArrestOverlay.cs`
- 新規：`Assets/_Scripts/Smuggling/SmugglingJailPoint.cs`
- 新規：`Assets/_Scripts/Smuggling/SmugglingJailLabor.cs`
- 新規：`Assets/_Scripts/Smuggling/Editor/SmugglingPrefabGenerator.cs`
- 新規：`Assets/_Scripts/Smuggling/SETUP.md`
- 変更：`Assets/_Prefabs/Player.prefab`
- 変更：`Assets/_Scripts/PlayerInteract.cs`
- 変更：`Assets/_Scripts/PlayerMovement.cs`
- 変更：`Assets/_Scripts/PlayerSpawnSync.cs`
- 既存・今回の土台：`Assets/_Scripts/Smuggling/SmugglingConfig.cs`
- 既存・今回の土台：`Assets/_Scripts/Smuggling/SmugglingAppearance.cs`

### 重要な仕様
- 昼夜判定は`DayManager`が管理する
- 共同所持金は`SharedMoneyManager`、個人収支記録は`PlayerEarning`が管理する
- 運び屋の進行、紙袋所持、逮捕、牢屋労働状態は`SmugglingPlayer`が管理する
- 紙袋の中身抽選、報酬、罰金、警察AI、逮捕判定はServer側で処理する
- 渡し人と売人は夜だけ表示・操作可能になる
- 夜終了時に未配達の紙袋は失効する
- シーンに配置した警察のうち、夜ごとに1〜2体が活動する
- 警察の巡回範囲は各Prefabの子`Point 1`と`Point 2`で指定する
- 本番のPrefab／FBXは`SmugglingAppearance`の「本番モデル」で差し替える
- 牢屋労働は未定仕様のため、現在は作業台をEで10回操作する仮実装

### 影響範囲
- 運び屋バイト
- 警察AI
- プレイヤー操作
- プレイヤーの朝リスポーン
- 共同所持金と個人収支
- 昼夜切り替え
- マルチプレイ同期
- `Player.prefab`
- GameRoomへ配置するNPC・警察・牢屋関連Prefab

### 確認状況
- C#ランタイムコードの個別コンパイル：確認済み（エラー0）
- C# Editorコードの個別コンパイル：確認済み（エラー0）
- Unity Editor全体コンパイル：未確認（既存Shader Graphパッケージの`GUID`エラーで停止）
- 仮Prefab自動生成：未確認（Unity Editor全体コンパイル待ち）
- Host動作：未確認
- Client動作：未確認
- 逮捕から翌朝の牢屋労働・釈放：未確認
- 既存機能：未確認

### 必要なInspector・Scene設定
- Unityのコンパイル後、`Tools > Roomies > 闇バイト > 仮プレハブを生成・修復`を実行する
- GameRoomへ渡し人、売人、警察2体、牢屋地点、牢屋作業台を配置する
- 各警察の`Point 1`と`Point 2`を巡回させたい道の両端へ移動する
- 牢屋地点と作業台は、プレイヤーが外へ出られない牢屋内へ配置する
- 詳細は`Assets/_Scripts/Smuggling/SETUP.md`を参照する

### 未完了・次の作業
- 既存Shader Graphパッケージのコンパイル問題が解消した状態でUnity全体を再コンパイルする
- 仮Prefabが`Assets/_Prefabs/Smuggling`へ生成されることを確認する
- GameRoomへ各Prefabを配置してHostで一連の進行を確認する
- Clientで紙袋所持、警察追跡、逮捕演出、牢屋移送、報酬・罰金同期を確認する
- 警察が壁や地形へ引っ掛からないよう、実際のマップ上で巡回地点と速度を調整する
- 本番モデルへ差し替え後、位置・回転・スケールを調整する

---

最終更新: 2026-07-11
現在フェーズ: Steamマルチプレイ不具合調査

## 現在の状態

- 完了: `me_from_soso` の内容を `main` に反映、シーン遷移・スポーン構成の修正、ロビーコード検索の診断ログ追加、Steam transport設定の修正
- 作業中: なし
- 未確認: Unityプロジェクトが別インスタンスで起動中のためバッチ検証不可。2つのSteamアカウントで検索結果ログと実機接続を確認
- 問題: Steam経由の実機接続結果は未確認。Unityプロジェクトが別インスタンスで起動中のためバッチ検証不可
- TODO: 2つのSteamアカウントでMainMenuSteamから接続し、P2Pソケット生成・クライアント接続・GameRoom同期を確認
- 次にやること: ホスト側の `StartHost: True` とクライアント側の `クライアント接続成功` を確認

## 変更履歴

| ID | 内容 | 結果 | 変更ファイル | 次 |
|---|---|---|---|---|
| 2026-07-11-01 | `me_from_soso` を基準に `main` を整理 | 実装済み・未確認 | `PROGRESS.md` | Unityで動作確認 |
| 2026-07-11-02 | Steamマルチプレイのシーン遷移・スポーン構成を調査 | 調査完了 | `Assets/_Scenes/MainMenuSteam.unity`, `Assets/_Scenes/GameRoom.unity`, `Assets/_Prefabs/Player.prefab`, `Assets/_Scripts/Network/SteamLobby.cs` | Unityログで停止地点を確認し構成修正 |
| 2026-07-11-03 | GameRoomの重複NetworkManagerを削除し、スポーン地点をSpawnPoint専用構成へ修正 | 実装済み・未確認 | `Assets/_Scenes/GameRoom.unity` | 2アカウントでSteam接続とシーン同期を確認 |
| 2026-07-11-04 | JoinLobbyWithCode〜LobbyMatchList_tの結果数・ID・Code・IOFailureログを追加し、検索結果数制限を解除 | 実装済み・未確認 | `Assets/_Scripts/Network/SteamLobby.cs`, `PROGRESS.md` | 2アカウントで検索ログを確認 |
| 2026-07-11-05 | SteamNetworkingSocketsTransportへ渡す空の設定要素を除去し、起動時にも設定配列を正規化 | 実装済み・未確認 | `Assets/_Scripts/Network/SteamLobby.cs`, `Assets/_Scenes/MainMenuSteam.unity`, `PROGRESS.md` | 2アカウントでP2P接続とGameRoom同期を確認 |

---

## 2026/07/21（12回目）

### 今回の変更
- スロットの一文字切替表示を、上下の隣接絵柄が見える3段リール表示へ変更
- 記号ごとに色を分け、各リールの背面グローと中央の当選ラインを追加
- 3本同時停止をやめ、左・中央・右の順に減速して停止する演出へ変更
- 2本一致時、最後のリール停止前に`ONE MORE...`を表示する期待演出を追加
- 数字キー`1`/`2`/`3`による賭け金選択を廃止
- スロットを見ている間だけ、マウスホイールまたは左右キーで賭け金を循環変更できるように変更
- インタラクト表示へ現在の賭け金と操作方法を表示
- TMPで`</alpha>`が露出する問題を修正し、フォントに依存しないTwemoji画像（🍒・⭐・🍀・💎・7️⃣）へ変更

### 変更ファイル
- `Assets/_Scripts/Slot/SlotMachine.cs`
- `Assets/_Scripts/PlayerInteract.cs`
- `PROGRESS.md`

### 確認状況
- Unity C#コンパイル：確認済み（今回の変更によるエラー0件）
- 既存の非推奨API警告：19件（今回の変更対象外）
- Host/Clientでの実プレイ表示と入力：未確認

### 次の確認
- Hostでスロットへ照準を合わせ、ホイールで`10 R / 50 R / 100 R`が切り替わること
- `E`で3本のリールが順番に停止し、結果確定後に報酬が反映されること
- Client側でも同じ停止結果とフィーバー表示が同期すること

---

## 2026/08/03｜Codex Unity MCP設定修正

### 今回の変更
- transport情報を持たない無効化用`mcp_servers.UnityMCP`定義を削除
- `RoomiesUnity`のRelay実行ファイルとUnityプロジェクトパスを、現在のPC上に実在するパスへ更新

### 変更ファイル
- `.codex/config.toml`
- `PROGRESS.md`

### 確認状況
- TOML構文解析：確認済み（有効なMCP定義は`RoomiesUnity`のみ）
- Relay実行ファイルとUnityプロジェクトパスの存在：確認済み
- Codex CLIによるMCP起動確認：未確認（WindowsApps内の`codex.exe`起動がAccess denied）
- Codexデスクトップでのチャット再作成とUnity接続：未確認

### 変更履歴

| ID | 内容 | 結果 | 変更ファイル | 次 |
|---|---|---|---|---|
| 2026-08-03-01 | CodexのUnity MCP設定エラーを修正し、現PCのRelay・プロジェクトパスへ更新 | 実装済み・未確認 | `.codex/config.toml`, `PROGRESS.md` | CodexでRoomiesを開き直し、チャット作成とUnity接続を確認 |
