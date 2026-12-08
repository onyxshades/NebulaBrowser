cmake_minimum_required(VERSION 3.20)
project(NebulaNative LANGUAGES CXX)

set(CMAKE_CXX_STANDARD 17)
set(CMAKE_CXX_STANDARD_REQUIRED ON)

add_library(Nebula.Native SHARED src/nebula_native.cpp)
set_target_properties(Nebula.Native PROPERTIES
    CXX_VISIBILITY_PRESET hidden
)

if(MSVC)
    target_compile_options(Nebula.Native PRIVATE /W4)
else()
    target_compile_options(Nebula.Native PRIVATE -Wall -Wextra -Wpedantic)
endif()
