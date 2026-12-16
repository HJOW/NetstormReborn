cmake_minimum_required(VERSION 3.20)
project(battle_menu_probe LANGUAGES CXX)
add_executable(battle-menu-probe probe.cpp "${REPO}/cpppj/src/client/NativeBattleInfoMenus.cpp" "${REPO}/cpppj/src/client/KnowledgeSort.cpp" "${REPO}/cpppj/src/o/RawBattleOptionText.cpp" "${REPO}/cpppj/src/o/RawBattleOptionMutation.cpp")
target_include_directories(battle-menu-probe PRIVATE "${REPO}/cpppj/src")
target_compile_features(battle-menu-probe PRIVATE cxx_std_20)
target_compile_options(battle-menu-probe PRIVATE /utf-8 /Gy /GL-)
target_link_options(battle-menu-probe PRIVATE /OPT:REF)

