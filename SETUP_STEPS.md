# Slot Machine - Setup Steps (Unity + Visual Studio 2022)

## A. Project banav (10 min)
1. Unity Hub -> New project -> **2D (Built-in Render Pipeline)**, nav: `SlotMachine`, Unity 2022 LTS kiwa navin LTS.
2. Unity band kar. Ya zip madhla **`Assets` folder** navin project madhe copy-paste kar (merge / replace).
   Pan `.gitignore`, `README.md`, `Reference` ani `Build` folder project **root** madhe taak (Assets chya barobar).
3. Unity parat ughad. Scripts compile hotil. Console madhe red error nasla pahije.
4. Check: `Edit -> Preferences -> External Tools -> Visual Studio 2022`.

## B. Sprites configure kar
- `Assets/Sprites` madhe sagle PNG: **Texture Type = Sprite (2D and UI)**.
- `Yes_No_Btn.png` ani `slot_machine_buttons-02/03/04.png`: **Sprite Mode = Multiple** -> Sprite Editor -> Slice -> Grid By Cell Count (Yes/No: 2 col x 3 row, buttons: 3 col x 4 row, jar tya sheet var tase distat asel tar; nahitar Automatic).
- Menu var **Slot Game -> 2. Create Symbol Data Assets** click kar. `Assets/ScriptableObjects` madhe Seven, Bell, Cherry, Bar tayar hotil.

## C. Scene hierarchy (Canvas = Scale With Screen Size, 1920x1080)
```
Canvas
 |- Background          (Image: bg_gradient, stretch full)
 |- Machine             (Image: slot-machine1, Set Native Size)
 |   |- Reel1  [Reel script]
 |   |    '- Window  (RectTransform + RectMask2D, width ~116, height 214)
 |   |- Reel2  [Reel script]  -> Window
 |   '- Reel3  [Reel script]  -> Window
 |- ReelFrame           (Image: slot-machine5, reel windows chya var, raycast off)
 |- Lever               (Button: slot-machine2/3 + red ball, OnClick -> OnSpinPressed)
 |- BalanceText, BetText, WinText, MessageText   (Legacy UI Text)
 |- SpinButton, BetUpButton, BetDownButton       (Button + sprites from arrow sheets)
 '- Popup (Image: popup.png)   -> PopupText, YesButton, NoButton
GameManager (empty object): SlotMachineController + WalletManager + UIManager + AudioManager
```
Tip: `slot-machine1` madhle 3 reel windows chya jagevar `Window` objects thev. Reel chya
`Window` che pivot **top-center** theva, mhanje positioning barobar yeil.
Reel order: Reel (symbols) **Machine chya mage** disla pahije, mhanje cabinet front la dista.
Jar symbols cabinet chya var dista astil tar Reel objects la Machine chya khali (hierarchy madhe varti) thev.

## D. Inspector connections
- **Reel1/2/3**: `Symbol Container` = tyacha `Window`. `Strip` = 8 symbols, example:
  Bar, Cherry, Bell, Bar, Seven, Cherry, Bar, Bell (SymbolData assets drag kar).
  Pratyek reel che order vegle theva mhanje natural distta.
- **SlotMachineController**: Reels (3), Wallet, Ui, Audio Manager (optional), Symbols = 4 SymbolData assets.
- **UIManager**: sagle Text / Button / Popup assign kar.
- **Button OnClick**: Spin -> `SlotMachineController.OnSpinPressed`, BetUp -> `OnBetUpPressed`,
  BetDown -> `OnBetDownPressed`, Yes -> `OnRestartPressed`, No -> popup baher (ya sathi `Application.Quit` kiwa fakt hide).

## E. Payout table (default)
| Symbol | Weight | Payout |
|---|---|---|
| Seven | 5 | bet x 50 |
| Bell | 15 | bet x 20 |
| Cherry | 30 | bet x 10 |
| Bar | 50 | bet x 5 |

Win chance ~15.6 %, return to player ~97 %. README madhe he lihi, reviewer la avadel.

## F. WebGL build
`File -> Build Settings -> WebGL -> Switch Platform -> Build` -> folder `Build/WebGL` nivad.
Compression: `Project Settings -> Player -> WebGL -> Publishing Settings -> Compression Format = Disabled`
(GitHub Pages sathi sope paste).

## G. Git commit plan (15+ commits)
```
git init
git add .gitignore README.md && git commit -m "Add gitignore and README skeleton"
git add Assets/Sprites && git commit -m "Import provided slot assets"
git add Assets/Scripts/SymbolData.cs && git commit -m "Add SymbolData ScriptableObject"
git add Assets/Scripts/RandomSymbolSelector.cs && git commit -m "Add weighted RNG selector"
git add Assets/Scripts/WinEvaluator.cs && git commit -m "Add win evaluation and payout logic"
git add Assets/Scripts/WalletManager.cs && git commit -m "Add wallet with bet options"
git add Assets/Scripts/Reel.cs && git commit -m "Implement reel scrolling and stop with bounce"
git add Assets/Scripts/SlotMachineController.cs && git commit -m "Add spin flow controller"
git add Assets/Scripts/UIManager.cs && git commit -m "Add UI manager and popup"
git add Assets/Scripts/AudioManager.cs && git commit -m "Add optional audio manager"
git add Assets/Scenes Assets/Prefabs Assets/UI && git commit -m "Build main scene layout"
git add Assets/Scripts/Editor && git commit -m "Add editor setup tools"
git add Build/WebGL && git commit -m "Add WebGL build"
git add README.md && git commit -m "Finish README"
git branch -M main
git remote add origin <your-repo-url>
git push -u origin main
```
Tip: commits ek ek karun diwas bhar tha pasarun kar, shevti ek sath nako.

## H. Bonus ideas (core zalyavar)
Wild symbol, free spins, autospin button, win-line flash, coin particles, sound effects.
