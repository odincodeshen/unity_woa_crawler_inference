# 在 Windows on Arm 上操作 Crawler 四足機器人

[English](DEMO.md) · [專案首頁](../README.md) · [驗證方式與報告](VALIDATION.md)

你負責設定路線和調整視角，預先訓練好的模型負責控制四條腿，Unity 則模擬關節、碰撞和地面摩擦。第一次操作時，建議特別留意**碰到第一個綠色方塊後的轉彎**。從這裡最容易看出機器人如何根據環境變化調整腳步。

## 第一次執行五站路線

1. 在 Windows on Arm 電腦上安裝並啟用 **Unity 6000.7.1f1 Arm64 Editor** 和 **Windows ARM64 Mono Player support**。下載並解壓縮專案，或用 Git 複製 repo。在 Unity Hub 加入包含 `Assets`、`Packages` 和 `ProjectSettings` 的資料夾，等待套件載入完成。
2. 選 **Tools > Crawler > Open Crawler**，按 **Play**，點一下 **Game** 視窗。機器人會立刻走向一個隨機目標。每一次嘗試稱為一個回合（Episode）。一般操作時，隨時可以改開新路線。
3. 找到右上角 **Route setup**。若面板已收合，點 **Edit route** 展開。拖曳第一條 **Distance per leg** 滑桿到 **15 units**，快速按鈕中沒有 15。再把下方第二條 **Bearing** 滑桿拉到**最左端**。如果已經顯示 **0°**，就不用調整。
4. 點左上角 **AI Inspector (I)**，接著點右上角 **Start 5 targets**。確認 **Reached** 顯示 **0 / 5**。路線設定面板會自動收合。

![第一條滑桿把距離從 25 調到 15，第二條將方位角從 90° 拉回 0°。](images/route-setup.gif)

Bearing 預設為 0°。錄影從 90° 開始，方便看清楚調整過程。兩段 GIF 來自 Arm64 Player 的自動操作錄影，黃框是額外加上的教學提示。

### 觀察第一次轉彎

當 **Reached** 變成 **1 / 5**，按 **P** 暫停。看看左下角哪些腳顯示 **Ground**，哪些顯示 **Air**。按 **M** 切到俯視，再按 **P** 繼續。方塊移到下一站時，機身仍有向前的慣性。腳也可能比機身早一步碰到方塊。這時你會看到藍色的機身軌跡畫出弧線，和連接目標中心的綠色虛線分開。

![左下角顯示四條腿的觸地狀態，第一次接觸後切換到俯視，最後完成五站。](images/ai-inspector.gif)

這次錄影用了 **16.23 秒模擬時間**完成 **5 / 5**。實際花費的時間與走過的軌跡可能不同。回合結束後按 **N**，可以再跑一次相同路線。每次使用的模型權重都相同。

## 右上角的路線設定

| 控制項 | 功能 |
| --- | --- |
| **Distance per leg** | 每段路線的設計長度，範圍為 10 到 60 個 Unity 單位。預設 25，快速按鈕有 10、25、40、60。 |
| **Bearing** | 第一個目標相對起點的方位角，範圍 0° 到 359°。0° 沿場景的 +Z，90° 沿 +X。旋轉鏡頭後，+Z 在畫面上不一定朝上。 |
| **Start single** | 使用目前的距離和方位角，開始單一目標回合。 |
| **Start 5 targets** | 以起點為圓心，五個目標依序相隔 60°。一次只顯示一個方塊，碰到後換站，機身保持當下的姿勢和動量。 |
| **Random** | 立刻改跑一個目標位置與期望速度都隨機的回合，並重設鏡頭。 |
| **Hide / Edit route** | 收合或展開設定。滑桿數值要等按下其中一個 Start 按鈕才會套用。 |

兩種自訂路線的期望速度都是每秒 9 個單位。實際速度會隨起步和轉彎而改變。試著固定 Bearing 為 0°，把距離從 15 改成 25，再從上方比較兩次轉彎的藍色軌跡。

## 左側資訊面板怎麼看

**Pretrained policy** 顯示模型名稱、目前程序架構和推論後端。請在獨立 Player 確認看到 **Crawler.onnx**、**Arm64** 和 **CPU**。CPU 指模型推論使用的後端，畫面仍可由 GPU 繪製。**Inference only** 表示只在本機執行推論，無須安裝 Python、PyTorch 或啟動訓練服務。

| 顯示欄位 | 代表意義 |
| --- | --- |
| **Episode / Reached** | 目前是第幾回合，以及本回合已經碰到幾個目標。 |
| **To goal / Path** | 機身到目前方塊的水平距離，以及本回合累積的水平移動距離。換站後，To goal 可能突然增加。 |
| **Speed** | 平滑處理後的水平移動速度，單位為每秒移動的 Unity 單位。暫停或結束時顯示 0。 |
| **Efficiency** | 把各段機身起點到終點的直線位移長度相加，包含目前這一段，再除以實際累積路程，最高為 100%。即使還沒抵達，走直線也可能得到高數值。 |
| **Leg / Total** | 目前路段與整個回合的模擬時間。一般路線每段限時 30 秒。這裡的 Leg 指一段路程。 |
| **Wins / Failures / timeouts / Resets** | 本次執行的成功次數、失敗與逾時合計、主動重設次數。開始新路線可能增加 Resets，同一回合中換站不會。 |

### 從 32 個觀察值到 20 個動作

攝影機是給觀察者看的。模型每次做決策時，Unity 會送入 **32 個數值**。下表從 0 開始編號。

| 輸入編號 | 感知內容 |
| --- | --- |
| 0 | 期望速度向量與平均速度向量之差的大小。 |
| 1–6 | 機身和八段腿部共九個部位的平均速度，以及期望速度，各用三個數值表示，方向以目標為基準。 |
| 7–13 | 從機身前方轉到目標方向的四個旋轉分量，以及目標在參考座標系中的三個位置分量。 |
| 14–15 | 向下射線測得的距離除以 10，未命中時為 1。接著是機身是否觸地。 |
| 16–31 | 四條腿依 0 到 3 排列，每條腿先上段再下段。每段各有觸地狀態與正規化的關節驅動上限。 |

上方長條圖顯示最近一次的 **20 個連續動作**，顯示範圍為 −1 到 +1。前 12 條綠色柱代表關節旋轉目標，後 8 條藍色柱代表驅動上限。四條腿各有上下兩個關節，合計 **8 個關節**。

對於編號 *i* 的腿，上段旋轉使用 *2i* 和 *2i + 1*，下段旋轉使用 *8 + i*，上下段驅動上限分別使用 *12 + i* 和 *16 + i*。以第 0 條腿為例，可以對照動作 **0、1、8、12、16**。

按 **I** 切換 **AI Inspector** 和 **Walking check**。左上角按鈕顯示的是下一個可切換的面板。當左下角出現四條腿的資料時，**Foot** 的 **Ground / Air** 分別代表下腿觸地和離地。**Upper / Lower** 表示上、下段關節可使用的最大驅動強度百分比。原始強度指令 0 對應 50%，這些百分比無法直接量出腳底受力。

關節驅動器讓腿朝指定角度移動。腳踩地向後推時，地面的摩擦力可以讓機身向前移動。第一次碰到方塊後，路線控制程式移動目標。下一次觀察值便會反映新方向與機身的運動狀態，同一個模型再據此調整四條腿的動作。

## 時間與鏡頭控制

| 按鈕或快捷鍵 | 功能 |
| --- | --- |
| **P** 或 **Pause / Resume** | 暫停或繼續一般回合。暫停時仍可調整視角。 |
| **Stop episode** | 提前結束，結果為 **STOPPED**。按 **N** 再開始。 |
| **N** | 回合結束後才生效。**Repeat route** 重跑上次的自訂路線，隨機模式的 **Next episode** 會產生新目標。 |
| **M** 或 **Overview / Follow** | 在俯視與平滑跟隨視角之間切換。進入俯視時會收合路線設定。 |
| **Left / Right / Higher / Lower** 或滑鼠右鍵拖曳 | 繞著機器人改變觀看角度。請在控制面板外的 3D 畫面拖曳。 |
| **Zoom + / Zoom −** 或滑鼠滾輪 | 調整鏡頭距離。旋轉或縮放會回到跟隨模式。 |
| **V** 或 **Reset view** | 恢復預設的跟隨角度與距離。 |
| **Esc** | 離開獨立 Player。在 Editor 中請使用工具列停止 Play Mode。 |

## 分辨抵達目標與行走驗證

**RUNNING** 代表行走中，**PAUSED** 代表暫停。回合結束後畫面會停住。**SUCCESS** 表示已碰到所有指定目標。**FAILED** 可能是機身或上腿碰到地面，或發生非預期重設，請看按鈕下方的原因。**TIMEOUT** 表示某一段超時。中途改跑新路線時，上一回合可能顯示 **STOPPED**。

**Validate episode (up to 20 s)** 會取代目前回合，以固定亂數種子開始獨立的行走檢查。如果找不到按鈕，先按 **I** 切回 **Walking check**。在 **VALIDATING** 期間，回合控制會鎖定。等到出現 **PASS** 或 **FAIL** 後，核對結果標示的回合編號。即使沒碰到方塊，穩定行走也可能通過，此時回合結果可顯示 **MEASURED**。

驗證會檢查 Arm64、CPU 推論、動作變化、移動、姿勢、觸地和回合是否連續。最低條件包括水平累積路程與最大水平位移各達 3 個單位、至少 70% 的取樣保持直立、至少 20% 的取樣有腳觸地，以及至少 20 次動作變化。完整測試與限制請見[驗證指南](VALIDATION.md)。

## 建置與常見問題

停止 Play Mode，選 **Tools > Crawler > Build ARM64**。保留輸出目錄中的相依檔案和授權聲明，執行 `Build-Crawler-ARM64/CrawlerTutorial.exe`。請在 Player 中再次確認架構和推論後端，單看 Editor 架構無法判定 EXE 的架構。

- **只看到空場景**　從 Crawler 選單開啟 [CrawlerTutorial.unity](../Assets/CrawlerDemo/CrawlerTutorial.unity)，確認套件載入完成，並檢查 Console 是否報錯。
- **快捷鍵沒反應**　點一下 Game 畫面，確認目前沒有執行驗證。**N** 要等回合結束才能用。
- **找不到滑桿或驗證按鈕**　點 **Edit route** 展開滑桿，或點 **Walking check (I)** 顯示驗證功能。
- **想追查結果**　在 `%USERPROFILE%\AppData\LocalLow\OdinShen\CrawlerTutorial` 下開啟 `CrawlerEpisodes\<session>\episodes.json` 查看回合紀錄，或開啟 `CrawlerReports\<run>\crawler-report.json` 查看行走驗證。

## 對照程式碼與來源

可依序閱讀[機器人控制策略的輸入和輸出](../Assets/ML-Agents/Examples/Crawler/Scripts/CrawlerAgent.cs)、[關節驅動](../Assets/ML-Agents/Examples/SharedAssets/Scripts/JointDriveController.cs)、[回合控制](../Assets/CrawlerDemo/CrawlerEpisodeController.cs)及[驗證程式](../Assets/CrawlerDemo/CrawlerVerification.cs)。[模型及範例來源](../ThirdParty/UnityMLAgents/SOURCE.md)和[授權與商標聲明](../THIRD_PARTY_NOTICES.md)列出 Unity 上游內容與本專案的修改範圍。
