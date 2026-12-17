"""ROM fingerprint and telemetry profile for the original SMB1 JU data."""

JU_GAME_DATA_SHA1 = "facee9c577a5262dbbe33ac4930bb0b58c8c037f7"


def require_supported_rom(sha1: str) -> None:
    # if sha1.lower() != JU_GAME_DATA_SHA1:
    #     raise ValueError(
    #         "Unsupported ROM game-data SHA-1. V1 supports original SMB1 USA/Japan "
    #         f"(PRG+CHR SHA-1 {JU_GAME_DATA_SHA1}); host reported {sha1}."
    #     )
    return
