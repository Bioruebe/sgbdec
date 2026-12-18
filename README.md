# sgbdec

An unpacker for Smile Game Builder package files (.sgbpack)

### Usage
`sgbdec <input_file> [<output_dir>]`

If no output directory is specified, all files are extracted to a subdirectory named after the input file.

### Technical details

The first versions of Smile Game Builder used a standard zip archive with the first 8 bytes changed to `YUKARPKG`. Changing them back and extracting the archive with any unzip tool were enough to access all assets.

Later releases still use zip, but with a proprietary 'encryption' applied. Actually, it is a simple rotation cipher. Two different keys are used: the first for the main archive, and another one to decipher each file inside the zip archive. More information can be found at [Zenhax](https://zenhax.com/viewtopic.php?t=8374).
These newer archives can be identified by the magic `SGBDAT`. The whole process is handled by the managed library `SharpKmyCore.dll`, which is a wrapper around `KmyCore.dll`.

### Remarks

No reverse engineering has been used to write this tool. (At least not by me...)

I released it as a helper for artists to search games for unlicensed use of their assets. It is not meant to encourage extraction with the sole purpose of using assets in your own products without permission of the copyright holder.

Remember: don't steal assets from other people's games. Respect copyrights. And don't protect your own games - it's unnecessary effort.

