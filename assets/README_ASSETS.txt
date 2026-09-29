Chodiag assets
==================

Musica local opcional
---------------------

El archivo assets\soundtrack.mp3, si existe, es musica aportada por el usuario/generada externamente, por ejemplo con Google/IA u otra fuente externa.

Chodiag solo intenta reproducirla localmente durante la intro/diagnostico. No descarga musica, no la genera y no la necesita para diagnosticar.

Si falla el audio, el diagnostico continua. Si no existe el archivo, Chodiag sigue funcionando sin musica.

Flags:

- --no-music desactiva la reproduccion aunque exista el archivo.
- --music fuerza el intento de reproduccion local si existe.

No hay controles interactivos M/S dentro de la intro en esta version.

Copyright / redistribucion
--------------------------

No se reclama licencia externa sobre la musica incluida.

Si el ZIP se publica o se redistribuye publicamente, elimina la musica o revisa antes los derechos de uso y redistribucion.

Icono futuro
------------

Si se anade un icono propio, colocarlo como:

assets\Chodiag.ico

No se referencia todavia para no romper la build si falta el icono.
