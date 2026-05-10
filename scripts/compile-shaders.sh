#!/bin/bash
./dxc/bin/dxc -spirv -T vs_6_0 -fspv-target-env=vulkan1.2 -E VSMain ../assets/shaders/main.hlsl  -Fo ../assets/shaders/main-vert.spv
./dxc/bin/dxc -spirv -T ps_6_0 -fspv-target-env=vulkan1.2 -E FSMain ../assets/shaders/main.hlsl  -Fo ../assets/shaders/main-frag.spv