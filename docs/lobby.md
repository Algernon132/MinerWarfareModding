# Lobby and class selection

Static inspection of the supplied Steam build. Live layout and controller behavior still need verification.

- ScreenManager.Update passes HandleInput to the first eligible screen in reverse stack order. A new screen can own input while the lobby remains underneath. Verify transitions and held-button behavior on return.
- LobbyScreen.HandleInput calls Update_TitleMode before routing to Update_Lobby_State or Handle_Weapon_Input. F1 through F4 are already consumed by title modes. get_weapon_mode checks title_mode == 3. The existing MinerClasses.AfterDraw polls input after the lobby has acted.
- Update_Lobby_State loops over four input positions. Handle_PlayerInput adjusts fav_level and costume_numbers, including the secondary costume in double_mode. InputHelper.get_virtual_state maps keyboard input to virtual controller state.
- get_all_ready requires at least one connected, joined position and every such position ready. Update_Ready_Timer starts at 180 ticks, resets on loss of readiness during countdown and calls start_game on expiry. start_game calls decide_level, adds the game screen and exits the lobby.
- MyGameScreen.Init_Player creates eight slots. Joined position i creates player i and, in double_mode, i + 4. The four-entry ready array is insufficient for individual class choices. Keep a separate selection per active miner.

## Proposed flow

Intercept the first all-ready transition before countdown. Push a class screen, preserving the lobby and costumes. Confirm each active miner independently. Back returns to the lobby and clears readiness so the screen does not reopen immediately. Revalidate connected slots when returning. Consume confirmation once, resume the existing countdown and invalidate confirmation on roster changes. Test shared-controller pairs, single keyboard, mixed devices, disconnects and rematches.

The current framework has no lobby input hook. Consider a targeted patch at Update_Ready_Timer and a GameScreen subclass. Keep gameplay DLLs separate. Confirm the desired interaction with in-game screenshots first.
