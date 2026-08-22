/**
 * Lectura tipada de las variables de entorno VITE_*.
 *
 * Todo lo que lleve el prefijo VITE_ se incrusta en el paquete servido al
 * navegador y es por tanto público: aquí no puede residir ninguna credencial
 * que deba permanecer secreta. La clave de Google Maps se restringe por dominio
 * desde la consola de Google Cloud.
 */

function required(name: string, value: string | undefined): string {
  if (!value) {
    throw new Error(`Falta la variable de entorno ${name} (defínela en .env.local)`);
  }
  return value;
}

export const env = {
  apiUrl: required('VITE_API_URL', import.meta.env.VITE_API_URL),
  googleMapsApiKey: import.meta.env.VITE_GOOGLE_MAPS_API_KEY ?? '',
} as const;
