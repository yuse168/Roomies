# 怪しい館の片付けバイト：配置と確認

今回はしくみと箱の仮マップまで。画面付き Unity が開いていても C# の保存だけを行い、シーン・プレハブ・Build Settings の生成はゆせさんのメニュー操作で行う。batchmode は使っていない。

## Unity で押すメニュー（この順番）

1. Play Mode を止め、`Roomies/Mansion/1 Create Mansion Scene`。`Assets/_Scenes/MansionJob.unity` と `Assets/_Prefabs/Mansion/` の品物・トラック・帰還ベル・捨て場・マップを生成し、館を Build Settings に追加する。作成後は館を閉じ、元のシーンに戻る。既に館があれば生成し直さず、手直しを保持する。
2. `GameRoom` を開いてアクティブにし、`Roomies/Mansion/2 Place Job Flyer In Open Scene`。名前順で最初の SpawnPoint のそばに依頼のチラシを置く。家・掲示板のそばなど分かりやすい場所に動かし、埋まっていないことを確認して GameRoom を保存する。再実行では配置済みの入口を選択するだけで位置を保護する。
3. `GameRoomUI` を Additive で追加で開き、`Roomies/Mansion/3 Build Status In Open UI Scene`。人数・時間・積荷・損傷・帰宅後8秒の結果用ラベルを配置し、GameUIRefs に接続する。GameRoomUI を保存する。再実行では既存表示を選択し、作り直さない。

Play の開始時に開いておくのは通常の GameRoom と GameRoomUI。館を手で開いたまま開始すると重複読み込みを防ぐ案内が出るため、館のタブは閉じておく。通常の Steam ロビーから開始する場合は従来どおり。

## 調整するデータ

- `Assets/Resources/Balance/GameBalance.asset`：`mansionJobIntervalDays`（既定3。Day3,6,9…の朝）、`mansionJobSeconds`（300秒）、`mansionTrashReward`（ゴミ1つ20）、`mansionJobKinds`（既定 Clean → Ruined の繰返し。各要素を依頼の順番として編集できる）。新項目の書出しが必要なら既存の `Roomies/Balance/Rebuild Game Balance` を使う。
- 入口プレハブ `JobFlyer` の `cleanScene` / `ruinedScene` はどちらも `MansionJob`。本アートの別シーンを作ったら、ここだけ差し替えて両シーンを Build Settings に登録する。シーン名と `MansionKind` の役割を混同しない。種類はホストが依頼日から1回選び、NetworkVariable で全員に配る。クライアントは選ばない。
- Clean は `D:/TK230088/Leica/brain/tmp_roomies_mansion_concepts/03.png`（成金のゴミ屋敷マンション）、Ruined は `07_boro_b.png`（1番の洋館の廃墟寸前B）。今回画像の取り込み・見た目の作り込みはしていない。
- お宝の `DeliveryItem.useCustomValue` / `customValue` は任意の初期価格。館だけで有効にし、通常の配達箱の値段を変えない。仮のお宝は壺300・皿150・絵450・置物600、各4個。ゴミは0、4個。全てシーン上に配置済みの prefab instance になる。損傷率・衝突閾値・破損音は既存 DeliveryItem / GameBalance と共通。
- マップは町と同時にロードするため、仮位置は (1000,0,1000)。本アートも町と重ならない位置で作る。`MansionJobMap` の Entry / Exit / TruckBed / Items / Trash をインスペクターで接続する。表示だけの差替えは Visual 以下で行い、ルートの通信・物理・判定・Anchor は保持する。

## しくみ

入口を見て通常の使うキー（既定 E）で参加、再度で取消。全接続プレイヤーの参加が揃うとホストが NGO SceneManager.LoadScene(Additive) を実行し、全員の読み込み完了後に既存 PlayerSpawnSync.ServerTeleport で館の玄関へ移す。町の DayManager / SharedMoneyManager / 家具 / UI を破棄しない。館の間は日付タイマーを止め、出発・帰宅の移動中だけ既存 GameInputBlock で操作も止める。

品物は既存の持つ・投げる操作。手に持っている品物は荷台に入っていても精算対象外。荷台から出せば集計から外れ、帰宅時点の実価格で精算する。落下・衝突で減額し、割れて消えた品物の損失も Items の参照から残す。ゴミは専用捨て場に入れて手を離すと1回だけ回収され、報酬を終了時に合算する。

帰還ベルを E で押すと「帰る」に投票、再度で取消。全接続者の帰還投票かホストの制限時間で精算する。入金後に状態を帰宅中へ変え、同じ仕事を二重精算しない。全員の持ち物を解除し、元の町の位置への移動が同期されたことを確認して館だけアンロードする。家具の持ち込みも解除する。途中参加者は同期完了後に館へ合流し、元の位置がなければ入口の Return Anchor に帰す。切断者は投票の分母から外す。

読み込みタイムアウトが1人でもあれば出発を中止して町へ戻し、依頼は消化しない。ロード開始自体の失敗時も参加投票をクリアして再操作できる。正常に到着した依頼日は既存セーブに追加して覚え、同日にロードし直して再受注できないようにする。館の途中状態はセーブしないので、途中でゲームを終了した場合は通常の町から再開し、その依頼の未精算額は入金されない。

## 配置後に必要な確認（未実施）

1. Unity がスクリプトを取り込み、NGO の IL 処理まで Console エラー0であること。csproj を Unity から再生成し、通常の dotnet build も通ること。
2. GameBalance の間隔を一時的に1日にして、ホスト＋友達1人以上で開始。両画面に同じ `0/2 → 1/2 → 0/2` が出ること。全員参加時だけ同時に館へ移ること。
3. 館の4部屋・廊下・玄関・外のトラックへ歩いて行けること。お宝を持つ・投げる・落として減額・完全破損し、両画面の値札と損傷額が一致すること。
4. お宝を荷台へ入れる／取り出す／手に持ったまま荷台へ入る、ゴミを捨て場へ入れて離す操作で集計を確認。新品を全て運びゴミも全回収した場合は 6,080。壺を1つ完全破損すれば、他を全回収した場合は運んだ額5,780・割った額300。
5. 帰還投票の取消と全員一致、別の回で制限時間切れを確認。入金が1回だけで、全員の町への帰宅後に館が外れ、日付・家具・共同口座・UIが維持されて時計が再開すること。
6. 参加待ち／館内の切断、館内への途中参加、移動中に家具を持っている場合、シーン未登録や読み込みタイムアウトの復帰を確認。
7. 同日の再受注不可（セーブを読んでも不可）、次の依頼日の再受注、Clean / Ruined の切替と両画面の種類表示が一致すること。確認後は間隔を元の値へ戻す。

## 今回実行した確認

- Assembly-CSharp / Assembly-CSharp-Editor の dotnet build：0エラー、既存警告16。新規ファイルと前任 MansionJobRules が Unity 生成 csproj に未収録だったため、`D:/Bonchan/Roomies_save_reports/mansion-validation.targets` に Compile を一時追加して検証。csproj 本体は編集していない。
- 前任の MansionJobRulesTests 3本：同じテストソースと Unity 配布 NUnit を、プロジェクト外の .NET console から実行して全通過。これは Unity EditMode テストランナーでの実行ではない。
- Unity のメニュー実行、シーン生成結果の目視、NGO IL 処理、Steam の複数人プレイは未実施。今回直接シーンファイルは作成・編集していない。

## ドキュメントと既存コードの不一致

AGENTS.md は UITheme をエディタからだけ使い、UIを実行時に生成しない方針だが、既存 PlayerInteract.Start は UITheme.BuildInteractChip を呼び操作チップを実行時生成している。今回の E 操作はこの既存 PlayerInteract → HomeAppliance の経路に従った。今回追加する人数・時間・結果の UI 自体は GameRoomUI へエディタ配置し、実行時生成はしていない。この既存チップの修正は行っていない。