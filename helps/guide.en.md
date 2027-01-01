# Playing NetStorm 11.01

NetStorm is a strategy game about bridging between floating islands, gathering resources and placing fixed combat units and defenses. Most combat units fight from their construction site. Protect your mobile priest and transports while expanding your bridges and energy coverage.

## Start your first game

1. Extract the complete distribution and run `Netstorm.exe`. For webpj, open the served game and click the start screen.
2. Begin with the Early Missions training. Read the instructions and dismiss the briefing with its visible button. Choose campaigns from Campaigns.
3. Find the production deck on the left, your Storm Power balance at the top, and the priest and temple on your island. Right-click units or buttons for information and available actions.
4. Pick a bridge piece and move the cursor over the sky. Place it at a valid position connected to your network and extend toward another island. Shape and orientation affect placement.
5. Select a transport and click a geyser to gather crystals. Watch for broken bridges and enemy fire along its route.
6. Prepare workshops and matching energy with your priest, then place combat units from the deck. Follow the briefing and objective display for the mission's victory condition.

## Basic controls

| Input | Use |
| --- | --- |
| Left click | Select, set a destination, take or place a deck piece, depending on the current cursor and selection |
| Right click | Object information, context actions or cancel selection. Rotates a held piece |
| Hold left button | Alternative right click for object information. Main Options offers 1.0–3.0 seconds, default1.5, or off. Does not rotate held pieces |
| P / R / N | P and R select the priest; N selects the next transport |
| Q W A S Z X | Choose the six bridge deck slots |
| C / D | Change rotation mode / take the last production item |
| Arrow keys | Move camera; text editing, chat and piece rotation take priority |
| Esc | Game menu; may first close a submenu or current selection |

After canceling production or selection, check the cursor. With full-screen edge scrolling enabled, move the pointer to a screen edge to scroll the map. Keep the UI separate from the map and recheck placement after rotating.

## Storm Power and energy are different

**Storm Power (SP)** pays for production, construction and upgrades. Transports bring crystals from Storm Geysers to create income. Geysers can run dry, so prepare routes to other resources. A transport cannot carry a crystal and a priest at the same time.

**Energy** determines which themed units can be built at a location. Check the coverage of Rain, Wind and Thunder Generators and temples. Sufficient SP alone does not provide energy or space. Protect your generators from enemy fire.

## Temples, workshops and priests

The priest is a vital mobile builder and ritual participant. Temples support your home production and energy, while workshops produce combat units of their theme. Assign knowledge to a workshop production slot, then take that unit from the deck. Upgrades add slots but cost SP. Choose production assignments carefully.

Combat units have different ranges and firing directions. Sun, Ice and Thunder Cannons need suitable orientation; Vander Towers engage air targets. Stone, Wind and Ice Towers and Bulwarks protect your attackers in different ways. Compare the [illustrated unit reference](units.en.html). In 11.01 the Sun Disc Thrower costs 200 SP and the Stone Tower costs 300 SP.

## Capture and sacrifice

Reduce an enemy priest to half health or less to immobilize them. A transport can take the captive to an altar; send your own priest there to perform the ritual. Heavy damage to your priest or altar can interrupt it. Ground transports require a connected route.

Not every mission ends with the same ritual. Read its objectives and restrictions first. LAN battles also impose a sacrifice delay and use different reward/knowledge choices. See the [priest](units.en.html#priest), [altar](units.en.html#altar) and transport descriptions.

## Campaigns, skirmish and LAN

Campaigns follow mission briefings and unlock order. Choose Skirmish from Campaigns, set AI count, each AI's difficulty and alliances, and up to five banned units. The battle starts on random islands. Cancel returns to campaign selection. In webpj and elecpj you do all of this on one screen: add AI players to your side or the enemy side and pick banned units from their pictures.

cpppj, dotnetpj and elecpj offer TCP/IP multiplayer. One player opens a local server; others discover it or enter its IPv4 address and optional port. The server must be running. Connections across different networks require the server's remote acceptance setting and suitable network configuration. Use matching game and active mod content. webpj has no LAN play. The official online servers no longer operate.

## Make your own maps

Choose Edit on the main menu to make maps. webpj and elecpj have a different scenario screen, and the web version also handles files differently. Both are described below.

1. Choose Create New Map and enter a name using English letters and digits. You can also pick an existing map from the list. If there are many maps, type part of the name in the search box or turn pages with the arrow buttons (Page Up/Down).
2. Place islands, bridges, buildings and priests. An AI player needs its own priest before it can fight.
3. Press Esc and open Edit → Scenario.... Set the starting money, the units you can use, AI names and alliances, and the briefing, victory and defeat messages.
4. Open Languages to choose a language and add translations. Text you have not translated appears in the default language.
5. Choose Save changes, then press Esc and use Game → Test Battle to try the map.

- **Sharing:** a map is a single `name.nsmap` file. It is stored in `%USERPROFILE%\Saved Games\Netstorm\CustomMaps\D` (`$HOME/.netstorm/CustomMaps/D` on Linux and Mac). Put maps you receive in the same folder.
- **Older maps:** maps made of `.fort` and `.english` files still open. Saving one creates a new `nsmap` file and leaves the original files alone. From then on the `nsmap` file is used.
- **Maps that will not open:** the game tells you why when a map is damaged or was made with a newer version.

### The scenario window in webpj and elecpj

Edit → Scenario... opens a window with tabs.

- **Basics, Player and Buildable units:** set the title and rules, the starting storm power and the units you can use. Click a unit's picture to turn it on or off.
- **AI players and Alliances:** compare and change AI players in one table. An empty cell uses the value under All AI. In the alliance table, click who is allied with whom.
- **Messages:** pick a message on the left and edit its text and buttons in the middle. The right side shows it just as it looks in the game.
- **Translation:** change Editing language at the top to translate while you see the default text.
- **Saving:** nothing changes until you choose Save. Fix any values marked in red first. Cancel or Esc asks before discarding your changes.

### Making maps in the web version

- **Starting:** Edit shows Create New Map and Load Map instead of a list of maps. Load Map lets you pick an `nsmap` file from your device. It cannot open `.fort` files.
- **Saving:** saving downloads a `name.nsmap` file. Save in the scenario screen, Save as..., and Yes when you leave for the main menu all count as saving.
- **Take care:** the map you are editing exists only in the web page. It is lost if you close the tab without saving. The browser asks you first, but phones may not, so save before you close it.
- **Continuing later:** open the downloaded file with Load Map. The same file also opens in cpppj, dotnetpj and elecpj.
- **Test Battle:** it starts without downloading a file. If you leave the battle straight to the main menu, the game asks whether to save the map.

## Twisted Tide

This defense campaign is new in 11.01. Find it at the bottom of the campaign list. It is available in all four versions. There are six stages, and winning one opens the next. Winning the first also opens a seventh stage that never ends.

- **Goal:** Stop every creature that comes down the dark red bridge toward your temple. You lose if the temple falls and win if it outlasts the final wave. You have no priest. When a stage ends, you see your play time, the enemies you destroyed and the storm power you had left.
- **Time to prepare:** On Normal, you start with 2000 storm power. The geysers are far from your temple, so build bridges out to them or use flying transports. The first wave comes after three minutes. After that, you get 30 seconds once every enemy is gone. The top center of the screen shows the wave number, the time left and the enemies left.
- **Starting early:** When you are ready, press ESC and choose Game → Start Next Wave Now.
- **Income:** Besides what you collect from geysers, each enemy you destroy pays 25% of its value. An enemy that reaches the temple damages it, disappears and pays nothing.
- **Where to build:** If you build only beside the temple, enemies pass before your guns are ready. Extend your own bridges and set up near the dark red bridge first. Later waves include flying enemies, so keep some units that can shoot upward.
- **What is different:** The dark red bridge never cracks, cannot be destroyed and cannot be salvaged. The Sun Workshop starts at Level III. Enemies gain health with every wave, and large waves arrive in three groups. You cannot see or build in the hidden area at the top of the map. An [Arc Spire](units.en.html#thunderfence) costs double, 800. [Acid Barricades](units.en.html#rainfence), [Crystal Crabs](units.en.html#rainwalker) and spells are not available.
- **Upgrades:** Right-click (or press and hold) one of your attack units or generators and choose "Upgrade costs". Units can reach level 10. The first upgrade costs the unit's build price, and each later one costs 20% more than the one before. Every upgrade raises maximum HP and damage by 20% over the previous level. The range of attack units and the energy range of generators grow by 10% of the original value, up to level 3 only. The unit stops for 4 seconds, then its HP is full again. An Arc Spire's damage grows by only 5% of its original value per level. The temple and the workshops cannot be upgraded this way. Salvaging a unit returns up to 25% of its build price plus what you spent on its upgrades.
- **Difficulty:** The difficulty setting changes the enemies' health and your starting storm power: 3000 on Very Easy, 2500 on Easy, 2000 on Normal, 1500 on Hard and 1000 on Very Hard.
- **Endless Tide:** The seventh stage cannot be won. Enemies keep coming along two roads and get tougher with every wave. The stage list shows the highest wave you have reached, and the record stays even if you leave partway.

## Difficulty and display

Initially you can select Easy, Normal or Hard; Normal is the default. Easy slows enemy AI construction/production decisions and reduces resource transports. Hard gives enemies more starting SP and an extra resource transport, while reducing basic geyser reserves. Hard and above use the improved attack strategy.

Completing Final Confrontation on Normal or Hard permanently unlocks Very Hard. Losing The War Begins!, Master of Whirligigs or Save the Islands! on Easy or Normal permanently unlocks Very Easy. Reset All clears these unlocks.

Options controls language, volume, display, edge scrolling and long press. Desktop editions support widescreen. cpppj scales a logical 1280-wide view with FSR at large output resolutions; dotnetpj offers high resolutions when device setup succeeds. webpj follows the browser view size. Basic/enhanced output availability depends on the edition.

## Saving and troubleshooting

Windows desktop editions save settings, progress, custom maps and logs under `%USERPROFILE%\Saved Games\Netstorm`. Supported Linux/Mac desktop editions use `$HOME/.netstorm`. Web saves use the current origin's localStorage; clearing site data can remove them. Mod installation is explained separately in moddev.

| Problem | Check first |
| --- | --- |
| Cannot place a unit | SP, matching energy, space, bridge connection, orientation and mission production permissions |
| Transport stopped | Connected bridges, exhausted geyser, cargo, return location and enemy fire |
| Input unresponsive | Briefing, context menu, chat, pause and active window |
| No sound | Sound/music options and system settings. The web edition needs the initial click |
| LAN connection fails | Running server, address/port, matching game and active mods, server remote acceptance |

After confirmation, Reset All clears settings, campaign progress and installed mods. Desktop editions exit; the web edition reloads. Custom maps and logs remain. When reporting a problem include edition, version, mission, language, recent actions and logs. Use the [project repository](https://github.com/HJOW/NetstormReborn) for support and issue reports.
