#pragma once
#include "INes.h"
#include "Device.h"
#include "InstructionInfo.h"
#include "Frame.h"
#include "CompactFrame.h"
#include <cstddef>
#include <vector>

class Cpu;
class Ppu;
class Bus;
class Apu;
class Ram;
class Controllers;
class Dma;
class Dummy;

class Nes
{
private:
	Cpu* cpu_;
	Ppu* ppu_;
	Apu* apu_;
	Ram* ram_;
	Bus* bus_;
	Controllers* controllers_;
	Dma* dma_;
	Dummy* dummy_;
	INes* i_nes_ = nullptr;

	uint64_t counter_ = 0x0;

	Frame frame_;
	CompactFrame compact_frame_;
		
	uint8_t dma_data_ = 0x00;

public:
	Nes();
	~Nes();

	uint8_t* GetRam() const;
	auto GetCpu() const -> Cpu* { return cpu_; }
	auto GetPpu() const -> Ppu* { return ppu_; }

	void SetINesHandle(INes* i_nes);
	auto GetINesHandle() const -> const INes& { return *this->i_nes_; }
	
	void Clock();
	void NextInstruction();
	void Reset();

	void SetControllerState(uint8_t controller_index, uint8_t state);
	void SetFrameBuffer(uint32_t* buffer) { frame_.SetPixels(buffer); }

public:
	std::vector<InstructionInfo> Disassemble(const uint16_t start_address, const uint16_t end_address);
	std::vector<InstructionInfo> DisassembleByCount(const uint16_t start_address, size_t count);

public:
	auto Frame() const -> const Frame* { return &frame_; }
	auto CompactFrame() const -> const ::CompactFrame* { return &compact_frame_; }

	auto ChrRom() const -> const uint8_t* { return i_nes_->ChrRom(); }
	auto ChrRomSize() const -> const uint32_t { return i_nes_->ChrRomSize(); }
};

typedef Nes* NesHandle;

#include "Cpu.h"
#include "Ppu.h"
#include "Ram.h"
#include "Bus.h"
#include "Apu.h"
