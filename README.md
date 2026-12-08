# Evan's VardaJV shader library
Hi, I've put together a repository for my favourite ISF shaders that are compatible with [Varda VJ](https://github.com/im-knots/varda).

Some of the shaders had to undergo some conversion to get the bindings to go from ShaderToy/ISF shader editor to the correct rust bindings for Varda.
No edits have been made to comments or the actual logic of each shader.

# How to use
## Option 1
It is as simple as cloning this repository to wherever you store your shaders.
If you have an existing directory that you store your external shaders in, just clone into there and Varda will search recursively for these.

> Note: For a custom shader directory you must specify in Varda's flags when running. eg. `--shader-dir=./varda-shaders` or `--shader-dir=<whatever>`

Run this in whichever directory you keep your shaders:
```bash
git clone https://github.com/realevanhughes/varda-shader-library.git
```

## Option 2
If you want to have them automatically show up, continue with these instructions.
### Linux
```bash
cd ~/.local/share/varda/shaders
git clone https://github.com/realevanhughes/varda-shader-library.git
```

### Mac
```bash
cd ~/Library/Application Support/Varda/Shaders
git clone https://github.com/realevanhughes/varda-shader-library.git
```

### Windows
```bash
cd %APPDATA%\Varda\Shaders
git clone https://github.com/realevanhughes/varda-shader-library.git
```
# Licensing
No changes have been made to attribution contained within each .fs shader.
Most of the shaders are under Creative Commons Attribution-NonCommercial-ShareAlike so please make sure to adhere to the requirements.

# Adding a shader
I'm open to adding more shaders if people are interested, please make sure to open an issue or PR depending.
In the issue/PR make sure to add a screenshot or video to make the process quicker for you. **Only shaders under an open-source license will be accepted.**