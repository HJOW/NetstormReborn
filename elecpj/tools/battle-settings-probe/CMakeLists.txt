cmake_minimum_required(VERSION 3.20)
project(battle_settings_probe LANGUAGES CXX)
add_executable(battle-settings-probe probe.cpp "${REPO}/cpppj/src/client/HudNsInfoMeta.cpp")
target_sources(battle-settings-probe PRIVATE "${REPO}/cpppj/src/client/RawCameraView.cpp" "${REPO}/cpppj/src/client/ClientChallengeGlobals.cpp" "${REPO}/cpppj/src/o/RawBattleOptionText.cpp" "${REPO}/cpppj/src/o/RawBattleOptionSlots.cpp")
target_sources(battle-settings-probe PRIVATE "${REPO}/cpppj/src/o/RawChallengeState.cpp")
target_include_directories(battle-settings-probe PRIVATE "${REPO}/cpppj/src")
target_compile_features(battle-settings-probe PRIVATE cxx_std_20)
target_compile_options(battle-settings-probe PRIVATE /utf-8 /Gy /GL-)
target_link_options(battle-settings-probe PRIVATE /OPT:REF)




