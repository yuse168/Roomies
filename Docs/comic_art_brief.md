# Roomies 絵の依頼書（導入コミック・ゲームオーバーの押し相撲・仕上げ）

作成 2026/12/04（Claude）。ゆせさんの依頼（12/4 18:53）の (a)。Leica が Codex に描いてもらうための一覧と依頼文。
台本の本体は `Assets/_Story/IntroComic.txt`（ゲームはこのファイルを読む。文を直すならそちら）。このファイルは絵の注文書。

---

## 0. 全部に共通の決まり（Codex に毎回渡す）

- **絵に文字を入れない。** 吹き出し・ナレーションの箱・効果の文字（バタン！など）・看板の字は、ゲームの側（Unity の文字）で重ねる。
  文を直せるようにするのと、日本語の字が崩れるのを避けるため。看板・はり紙・口座のびんのラベルは「字の無い板」で描く。
- 実在の店・会社・商品の名前とロゴは描かない。
- 背景は透かさない（PNG、不透明）。キャラだけの絵（§3）は透明の背景。
- 吹き出しを置く所を空けておく（各コマの「空ける所」）。
- 大きさ：wide（横長）2048×1024・tall（縦長）1024×1536・square（四角）1536×1536・splash（1 ページ全部）2560×1440。
  できあがりの名前はコマID（例 `P1-2.png`）。置き場所は `ArtSource/Comic/codex/`（取り込みは Claude がやる）。

### 絵柄（スタイル）

海外のアメコミ（1960〜90 年代の新聞・単行本のコミック）の描き方で、**中身は Roomies の 3D の見た目そのまま**。

- 太くて強弱のある黒い主線、ベタの影、ハーフトーンの網点（ベンデイ・ドット）、少し黄ばんだ紙の色、版ずれのような色のずれを少し。
- 色は Roomies の部屋に合わせて暖かめ（夜は紺と紫、明かりは電球色、差し色にネオンのピンク）。
- 構図はアメコミらしく：大胆な煽り・俯瞰、手前に大きく物を置く、集中線、動きのブレ線。

### キャラ（3D の見た目に合わせる。参考写真あり）

- 3 人とも同じ形の「ジェリービーンズ形」のつるっとした体。頭と胴の境目が無い縦長の豆。短い腕、太く短い脚、首なし。
- 顔：小さい黒い丸の目が 2 つ、その下に白い歯が 2 本見える小さな四角い口。鼻・眉・耳・髪・服は無い（表情は目の形・口・体の傾き・汗・怒りマークで出す）。
- 色：**ミドリ（green）** 若草色 #52C266、**アオ（blue）** 青 #2E7AEB、**モモ（pink）** ピンク #EB57AD。表面は少しマットなやわらかい質感。
- 参考の写真（同じ絵柄にそろえる元）：
  - `D:\TK230088\Leica\brain\tmp_roomies_report\img\f03_chara.jpg`（キャラの形と色。並んで立っている）
  - `D:\TK230088\Leica\brain\tmp_roomies_report\img\f15_emote.jpg`（部屋の中。黄色いソファ・ネコのネオン・散らかった床）
  - `D:\TK230088\Leica\brain\tmp_roomies_report\img\f02_town.jpg`・`f07_truck.jpg`・`f08_casino.jpg`・`f11_store.jpg`・`f13_pc.jpg`（町・配達・カジノ・コンビニ・PC）
- **大家さん（landlord）**：顔を見せない。ドアの外の背の高い影、光る丸めがね、指にかけた鍵束だけ。
- **貧乏神（binbou）**：§3 で設定画を先に作る。小さく、やせて、灰紫色の、ぼろの着物と破れたうちわ、ひたいに小さなこぶ、にやっと笑う口。
  Roomies のキャラと同じく「つるっとした豆形の体＋点の目」の作りに寄せる（和風のおばけを Roomies の形で）。怖すぎない、憎めない顔。

### 共通の英語の頭書き（Codex の各依頼文の前に付ける）

> American comic book panel, Silver Age / 1980s comic print style: bold variable-weight black ink outlines, spot blacks, Ben-Day halftone dots, slightly yellowed newsprint paper, subtle CMYK misregistration. Dynamic comic composition. Characters are three smooth jellybean-shaped blob creatures with no neck, short stubby arms and legs, two tiny black dot eyes and a small square mouth showing two white teeth, no nose, no hair, no clothes: GREEN (#52C266), BLUE (#2E7AEB), PINK (#EB57AD), matte soft surface. Match the reference screenshots of the 3D game. **No text, no letters, no speech balloons, no sound-effect lettering, no logos anywhere in the image.** Leave clean empty space where noted for balloons.

---

## 1. 導入コミック（16 枚）— まずこれ

流れ：タイトルで「あそぶ」→ ロビー → ゲーム開始 → **このコミック（ページめくり）** → DAY 1 の朝。
1 ページに 1〜4 コマ。コマは 1 つずつ「パッ」と出て、吹き出しと効果の文字が少し遅れてはじける。クリック・スペース・E で次、長押しかボタンでスキップ。

| # | ID | 形 | 場面（台本） | 空ける所 |
|---|---|---|---|---|
| 1 | C0 | splash | 表紙。古いアパートの小さな窓に 3 人がぎゅうぎゅうに顔を出している。下に町 | 上 1/3（題字） |
| 2 | P1-1 | wide | 雨の夕暮れの町。電線・高架・ネオン。人影まばら | 左上（ナレーション） |
| 3 | P1-2 | tall | ミドリが段ボール箱を抱えて店の裏口から追い出される。扉が勢いよく閉まる | 上 1/3 |
| 4 | P1-3 | tall | アオがアパートの扉の前でスーツケース。扉に字の無いはり紙。目が点 | 上 1/3 |
| 5 | P1-4 | tall | モモが雨の中、割れたブタの貯金箱からコインが数枚。しょんぼり | 上 1/3 |
| 6 | P2-1 | wide | 電柱の字の無いはり紙を、3 色の手が同時につかむ。手のアップ、集中線 | 右上 |
| 7 | P2-2 | wide | 3 人が顔を見合わせる。汗のしずく。夜の電柱の下 | 3 人の頭の上 |
| 8 | P2-3 | tall | 古いアパートの戸口。逆光の背の高い大家さんの影、光る丸めがね、鍵束。手前に 3 人の後頭部 | 上半分 |
| 9 | P3-1 | wide | 散らかった部屋（黄色いソファ・ネコのネオン・ピザの箱）で、字の無いラベルの大きなガラスびんに 3 人がコインを入れる | 上 1/4 |
| 10 | P3-2 | square | 4 つの小さな絵の寄せ集め：配達トラックと段ボール／カジノのスロット／コンビニのレジ／PC の株のグラフ | 上 1/5 |
| 11 | P3-3 | square | 夜の路地。フードの売人が紙袋を差し出す。奥にパトカーの赤と青の光 | 上 1/5 |
| 12 | P3-4 | square | 夜の部屋の窓に黒い泥棒の影。窓がガタッと揺れる | 上 1/5 |
| 13 | P4-1 | wide | ソファに 3 人。壁に字の無い目標の貼り紙（テレビ・家・飛行機の小さな絵だけ）を見上げる | 3 人の頭の上 |
| 14 | P4-2 | square | 3 人のこぶし（丸い手）を真ん中で合わせる。俯瞰、集中線 | 下 1/4 |
| 15 | P4-3 | square | 夜の窓の外。小さな貧乏神が窓枠の下からのぞいて、にやっ。中の 3 人は気づかない | 上 1/4 |
| 16 | P5-1 | splash | 朝。窓から朝日、3 人がのびをする。部屋は散らかったまま。明るい | 下 1/3 |

### Codex に渡す依頼文（共通の頭書きの後ろに付ける）

1. **C0** — Comic book cover composition, 2560x1440. A run-down two-story wooden apartment building at dusk, one small lit window where GREEN, BLUE and PINK are squeezed together peeking out, cheerful but cramped. Below, a dense Japanese suburban street with power lines and a railway overpass. Warm window light vs. purple evening sky. Keep the top third simple sky for a title.
2. **P1-1** — Wide establishing shot, 2048x1024. Rainy dusk in a Japanese residential town: power lines, an elevated railway, small shops with glowing blank signboards, puddles reflecting neon pink and amber. Very few figures, lonely mood. Empty sky in the upper-left corner.
3. **P1-2** — Tall panel, 1024x1536. GREEN being kicked out of the back door of a small shop, hugging a cardboard box of belongings, the steel door slamming behind with motion lines. GREEN shocked, eyes wide. Low camera angle. Top third empty.
4. **P1-3** — Tall panel, 1024x1536. BLUE standing in front of an apartment door with a suitcase, a blank paper notice taped to the door, BLUE's dot eyes shrunk in disbelief, a cartoon sweat drop. Narrow corridor, flat fluorescent light. Top third empty.
5. **P1-4** — Tall panel, 1024x1536. PINK sitting on a curb in the rain, holding a cracked pig-shaped piggy bank with only three coins falling out, droopy sad posture. Cold blue rain, one warm streetlight. Top third empty.
6. **P2-1** — Wide close-up, 2048x1024. A blank paper flyer on a wooden utility pole; three stubby round hands (green, blue, pink) grab it at the exact same moment from three directions. Speed lines radiating, dramatic. Upper-right empty.
7. **P2-2** — Wide panel, 2048x1024. Night, under the utility pole streetlight: GREEN, BLUE and PINK slowly turn to look at each other, awkward silence, sweat drops, suspicious side-eye. Empty space above their heads.
8. **P2-3** — Tall panel, 1024x1536. Doorway of an old apartment, strong backlight. A tall thin silhouette of the landlord, face completely in shadow except two glinting round glasses, a ring of keys dangling from one finger. In the foreground the backs of the three blob heads, small and nervous. Upper half mostly dark empty wall.
9. **P3-1** — Wide panel, 2048x1024. Inside a messy shared room: yellow sofa, purple rug, pizza boxes, cans, a pink neon cat sign on the wall (no letters). The three drop coins into a big glass jar with a blank paper label on a low table. Warm lamp light. Top quarter empty.
10. **P3-2** — Square panel, 1536x1536, split into four small inset vignettes like a comic montage: (a) a small delivery truck with cardboard boxes, (b) a casino slot machine with flashing lights, (c) a convenience store register counter, (d) a computer monitor with a rising and falling stock line chart. No readable text in any of them. Top fifth empty.
11. **P3-3** — Square panel, 1536x1536. A dark back alley at night: a hooded shady figure holds out a brown paper bag toward the viewer, red and blue police lights glowing at the far end of the alley. Noir mood, heavy blacks. Top fifth empty.
12. **P3-4** — Square panel, 1536x1536. Night, view from inside the room toward a window: the black silhouette of a burglar with a bag outside the glass, the window frame rattling with shake lines, curtains moving. Top fifth empty.
13. **P4-1** — Wide panel, 2048x1024. The three sit squeezed on the yellow sofa looking up at a paper goal sheet taped on the wall; the sheet has only three small doodles (a big TV, a house, an airplane) and no words. Hopeful mood, warm light. Empty space above their heads.
14. **P4-2** — Square panel, 1536x1536. Top-down view: three round stubby fists (green, blue, pink) bumping together in the center, impact burst and speed lines. Bottom quarter empty.
15. **P4-3** — Square panel, 1536x1536. Outside the apartment window at night: a small mischievous poverty god (see character sheet B1) peeks over the window sill with a sly grin, while the three inside are laughing and do not notice. Top quarter empty.
16. **P5-1** — Splash, 2560x1440. Bright morning: sunlight floods through the window into the messy room, the three stretch and yawn, ready for the day. Optimistic, warm golden light. Bottom third simpler (floor) for text.

---

## 2. ゲームオーバーのつなぎ（2 枚。押し相撲の前に出す）

| ID | 形 | 場面 | 空ける所 |
|---|---|---|---|
| G1 | wide | 部屋の床がぬけて、3 人と家具が下の暗い奈落へ落ちていく。上から大家さんの影がのぞく | 上 1/4 |
| G2 | splash | 奈落の上に浮かぶ丸い土俵。真ん中に大きくなった貧乏神が仁王立ちで手招き。3 人が土俵に着地 | 上 1/3 |

- **G1** — Wide panel, 2048x1024. The floor of the messy room cracks open and the three blobs plus the yellow sofa and pizza boxes fall into a dark purple bottomless abyss; from the hole above, the landlord's silhouette with glinting glasses looks down. Top quarter empty.
- **G2** — Splash, 2560x1440. A round sumo-ring-like stage (clay surface, straw rope border) floating alone above an endless purple abyss with drifting clouds and falling debris; in the center the poverty god, now large, stands with arms crossed beckoning; the three blobs land on the ring, startled. Top third empty.

---

## 3. 設定画（3D で作るための元。先に欲しい）

| ID | 中身 | 大きさ |
|---|---|---|
| B1 | 貧乏神の設定画：正面・横・後ろ・3/4、表情 3 つ（にやり・おどろき・すねる）。透明の背景 | 2048×1024 |
| B2 | 押し相撲のステージの設定画：浮いた土俵を斜め上から 1 枚、横から 1 枚（下の岩の形、まわりの浮かぶ瓦礫） | 2048×1024 |

- **B1** — Character turnaround sheet on transparent background, clean 3D-friendly concept art, NOT comic style: a small poverty god spirit for a cute game. Smooth bean-shaped body like the Roomies blobs, desaturated grey-violet skin, tiny black dot eyes, wide sly grin, a small bump on the forehead, a tattered patched grey kimono, a torn paper fan, wispy thin white hair tuft. Front, side, back, three-quarter views plus three face expressions (sly grin, surprised, sulking). Mischievous but likeable, not scary.
- **B2** — Environment concept art, clean painterly, NOT comic style: a circular floating sumo-ring stage about 10 m across, hard-packed warm clay top, thick braided straw rope ring border, the underside is a jagged rock chunk with roots; small floating debris around it (a sofa, a fridge, pizza boxes, rocks) above an endless purple-to-black abyss with soft glowing clouds far below. One view from above at 45 degrees, one side view.

---

## 4. 押し相撲のステージのテクスチャ（タイルできる物。仕上げ用）

| ID | 中身 | 大きさ |
|---|---|---|
| T1 | 土俵の土（固めた明るい土、細かいひび、ほうきの跡）。四方にくり返せる | 2048×2048 |
| T2 | 俵（太い縄を編んだ物）。横にくり返せる帯 | 2048×512 |
| T3 | 浮いた岩の下側（ごつごつした暗い岩と根）。くり返せる | 2048×2048 |
| T4 | 奈落の空（紫から黒、下に光る雲、遠くに浮かぶ瓦礫の影）。正距円筒（360°の空） | 4096×2048 |

色だけの絵でよい（凹凸の絵は Claude が作る）。すべて文字なし。

## 5. 仮の見た目を本番にするための絵（字の無い物）

| ID | 中身 | 大きさ |
|---|---|---|
| S1 | 配達所の看板の地（赤茶の鉄板・ペンキのはげ・ボルト。字を載せる真ん中は無地）。字（「配達受付」など）はゲームの側 | 2048×512 |
| S2 | 配達所の床（コンクリート、油じみ、タイヤの跡、黄色い線の一部）。くり返せる | 2048×2048 |
| S3 | 紙袋（クラフト紙のしわ、折り目、上の口の切れ目）。袋 1 枚の展開図 | 1024×1024 |

クローゼットと泥棒は形（3D）の作り込みで仕上げる予定なので、今は絵の依頼なし（要ればあとで足す）。

---

## 6. 絵が来るまで

- ゲームの側は、コマID ごとに仮の絵（色の板＋コマID＋場面の一文）を出して、流れ・めくり・吹き出し・効果の文字を先に作る。
- 絵が来たら `ArtSource/Comic/codex/` に置き、取り込みの道具で `Assets/_Art/Comic/` に縮めて入れる（作るのは (e)）。

## 7. ゲームの側の作り（決めたこと・あとで作る物）

### コミックをどこで、どうやって全員に見せるか
- GameRoom に入ってすぐ（新しく始めたときだけ。「続きから」では出さない）。画面は GameRoomUI に置く（UI のシーンにはネットワークの物を置かない決まり）。
- ページの番号は GameRoom 側のネットワークの物（新しい `StoryIntroSync`。NetworkVariable 1 つ）がホストから配る。
  **ホストが進める**（クリック・スペース・E・スキップはホストだけ効く）。ほかの人には「ホストが進めます」と出て、同じページを見る。途中から入った人も今のページから。
- コミックの間は 1 日目の時間を止める（DayManager の朝の始まりをコミックが終わるまで待たせる）。
- 1 人で遊ぶときは自分で進める。オプション（設定）に「導入コミックを毎回出す／出さない」は付けない（新しく始めたときだけなので）。

### ゲームオーバーの押し相撲「貧乏神ずもう」（ルール案）
- ゲームオーバーになったら G1・G2 のつなぎ → 全員を奈落の上の土俵へ移す（土俵は GameRoom の遠く離れた所に置いておく。実行時に作らない）。
- 始まりに貧乏神が 1 人にとり憑く（頭の上に乗る。だれかはサーバーが決める）。
- **押す**：左クリックで前へ体当たり（0.8 秒に 1 回）。当たった相手は後ろへ飛ぶ。とり憑かれている人が体当たりを当てると、貧乏神が相手へ移る（移ったあと 1.5 秒は戻せない）。
- **落ちる**：土俵から落ちたら 3 秒後に土俵の上へ戻る。貧乏神は落ちた人に付いたまま（落とした相手に押し付ける作戦が使える）。
- 60 秒。後半 20 秒は土俵のふちが少しずつ崩れて狭くなる。
- **結果**：貧乏神を持っていた合計の秒数がいちばん長い人が「今回の貧乏神」。順位と秒数を出して、ゲームオーバーの画面（もう一度／メインメニュー）へ。
  罰はゲームの数字に響かない見た目だけ（次の回のはじめ、その人の頭に小さな貧乏神が 1 日乗っている）。
- 1 人のときは押し相撲を出さない（そのままゲームオーバーの画面）。ホストは「とばす」で終われる。
- 押した・当たったの判定はサーバー（送るのは押した瞬間の 1 回だけ。毎フレームの確かめはしない）。貧乏神の持ち主と秒数もサーバーが持つ。
