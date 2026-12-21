import {Config} from '@remotion/cli/config';

Config.setVideoImageFormat('png'); // sem perdas até ao H.264
Config.setCodec('h264');
Config.setPixelFormat('yuv420p'); // o que o Windows toca sem instalar nada
Config.setColorSpace('bt709');
Config.setMuted(true);
