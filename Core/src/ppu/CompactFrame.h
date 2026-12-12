#pragma once

#include <cstdint>

#define COMPACT_FRAME_WIDTH 32
#define COMPACT_FRAME_HEIGHT 30

class CompactFrame
{
private:
    uint32_t internal_pixels_[COMPACT_FRAME_WIDTH * COMPACT_FRAME_HEIGHT]{};

public:
    uint32_t* pixels = internal_pixels_;
    bool frame_ready = false;

    void SetPixels(uint32_t* buffer)
    {
        pixels = buffer ? buffer : internal_pixels_;
    }
};
