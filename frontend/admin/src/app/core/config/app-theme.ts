import { definePreset } from '@primeuix/themes';
import Aura from '@primeuix/themes/aura';

export const appTheme = definePreset(Aura, {
  semantic: {
    primary: {
      50: '#f2f7ef',
      100: '#e4eedf',
      200: '#cadcc2',
      300: '#a6c39b',
      400: '#7aa570',
      500: '#59894f',
      600: '#3d6c3c',
      700: '#174c3c',
      800: '#123f32',
      900: '#0e3027',
      950: '#071d17',
    },
    colorScheme: {
      light: {
        surface: { 0: '#fafaf5' },
        primary: {
          color: '{primary.700}',
          inverseColor: '#ffffff',
          hoverColor: '{primary.800}',
          activeColor: '{primary.900}',
        },
      },
      dark: {
        surface: {
          0: '#ffffff',
          50: '#edf3ef',
          100: '#e2ebe5',
          200: '#c8d8ce',
          300: '#abbfb2',
          400: '#90a69a',
          500: '#72897c',
          600: '#526b5d',
          700: '#3c5246',
          800: '#2b3d34',
          900: '#202e27',
          950: '#18231d',
        },
        primary: {
          color: '#93c8aa',
          inverseColor: '#10231a',
          hoverColor: '#acd5bc',
          activeColor: '#7eb697',
        },
      },
    },
  },
  components: {
    message: {
      colorScheme: {
        dark: {
          info: { color: '{blue.300}' },
          success: { color: '{green.300}' },
          warn: { color: '{yellow.300}' },
          error: { color: '{red.300}' },
        },
      },
    },
  },
});
