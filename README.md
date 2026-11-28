# PS2RD CHT Manager

PS2RD CHT Manager is a Windows application for creating, editing and managing `.cht` cheat files for **Open PS2 Loader (OPL) / PS2RD**.

## Features

- Open PS2 ISO, compressed ZSO and ELF files
- Detect Game ID and mastercode
- Open and edit existing `.cht` files
- Add, edit, delete and reorder cheats
- Support for cheat descriptions
- Import cheats from `.pnach` files
- Select individual cheats during PNACH import
- Search, Select All and Deselect All during import
- Duplicate RAW-code detection
- PS2RD RAW-code validation
- Detection/filtering of unsupported or potentially encrypted codes
- Save PS2RD-compatible `.cht` files
- Move cheats Up/Down while keeping Game ID and Mastercode fixed at the top
- ESR patching for PlayStation 2 ISO images
- Detect whether an ISO is already ESR-patched before patching
- Patch compatible DVD-based PS2 ISO images for use with ESR

## Supported Game Images

| Format | Extension | Read Game ID / mastercode | ESR patching |
|--------|-----------|---------------------------|--------------|
| ISO9660 image | `.iso` | Yes | Yes |
| Compressed ZSO (ZISO) | `.zso` | Yes | No |
| PS2 executable | ELF (e.g. `SLUS_203.12`) | Yes | — |

**ZSO** is the LZ4-compressed image format supported by Open PS2 Loader. PS2RD CHT Manager reads ZSO files directly: only the parts needed (`SYSTEM.CNF` and the boot ELF) are decompressed in memory, so opening a ZSO takes about as long as opening an ISO and no temporary files are written. The file type is detected from its signature, so the extension does not matter.

ESR patching modifies the image in place and is therefore only available for uncompressed ISO files. To ESR-patch a ZSO game, patch the original ISO first and then compress it to ZSO.

## ESR Patching

PS2RD CHT Manager also includes built-in **ESR patching** for PlayStation 2 ISO images.

This allows a compatible DVD-based PS2 ISO to be patched for use with **ESR** on a real PlayStation 2. The program checks the ISO before patching so an image that is already ESR-patched is not patched again.

ESR patching is separate from the PS2RD cheat-file functionality and is included as a convenient tool for preparing compatible PS2 DVD images for ESR.

## Requirements

- Windows 10/11
- .NET 8

## Credits / Sources

PS2RD CHT Manager uses or is based on information and conversion logic from the following open-source projects:

- **PS2RD**  
  PS2 remote debugger and cheat engine.  
  https://github.com/mlafeldt/ps2rd

- **PS2 PNACH Converter**  
  PNACH parsing/conversion logic used as a reference for PNACH importing.  
  https://github.com/israpps/PS2-pnach-converter

- **CB2crypt**  
  Reference information for PlayStation 2 CodeBreaker code encryption/decryption.  
  https://github.com/mlafeldt/CB2crypt

- **OmniConvert**  
  Reference for PS2 cheat-code formats and conversion between different cheat devices.  
  https://github.com/pyriell/omniconvert

- **Open PS2 Loader**  
  Reference for the ZSO (ZISO) compressed image format.  
  https://github.com/ps2homebrew/Open-PS2-Loader

- **LZ4**  
  Block format specification used for the built-in ZSO decompressor.  
  https://github.com/lz4/lz4

## Disclaimer

PS2RD CHT Manager is an independent community project and is not affiliated with Sony, the PCSX2 project, Open PS2 Loader, or the authors of the referenced projects.

Always verify imported cheat codes before using them. Unsupported or encrypted cheat formats may require conversion before they can be used with PS2RD.
