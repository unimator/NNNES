#pragma once

#include <cstdint>

#define FRAME_WIDTH 256
#define FRAME_HEIGHT 240

class Frame
{
private:
	uint32_t internal_pixels_[FRAME_WIDTH * FRAME_HEIGHT]{};

public:
	uint32_t* pixels = internal_pixels_;
	bool frame_ready = false;

	void SetPixels(uint32_t* buffer)
	{
		pixels = buffer ? buffer : internal_pixels_;
	}
};
