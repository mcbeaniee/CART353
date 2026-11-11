##### *Final Project Revamp*
After having done a lot of research into the many topics I have brought up as necessary for my final project (the colorspace interactive visualizer) and attempting to start but being roadblocked by either a lack of knowledge or a lack of research. So, I am proposing to myself (and the class) a complete reversal and a new idea. Introducing: 

**Blindspot**
Blindspot is a procedurally generated security facility, a network of corridors, rooms and doors. The user is able to move around in the space, open doors, and sees by way of a network of cameras. The cameras are generated in every room, sometimes multiple of them, and player views themself through the fixed lens of these cameras. 
- Cameras will generate in ways so as to cover as much of the room as possible. They will raycast out to make contact with the player. If multiple cameras are viewing the player at once, both will appear on screen. 
- If the player is not detected by any camera at all, the player's screen will have no visual and will instead display a "no signal" error. 
The world of blindspot is meant to be infinitely generating and consistently connected. The world is divided into chunks of rooms, each of these rooms generated using the wave function collapse and methods deriving from [Marian Kleineberg's infinite city](https://marian42.de/article/wfc/) I am thinking of removing the verticality aspect of Kleineberg's method, removing the need for 2 of the parameters in the algorithm. With this though, I will try to retain some of the complexity by making interesting rooms in 3D using Blender. I will have to generate multiple types of corridors and allow those corridors to lead into rooms and generate with doors. Each of these will require an edge case. 
- It is more likely I am making an infinite hallway and door simulator rather than an infinite city, since in the city such as Kleineberg's, each slot is filled with a module. I don't think I need this to be the case for me, so I will look into other methods of procedural generation if needed. 
The basic methodology and process for this project will be: 
- Create very basic assets I can use to prototype the algorithm. 
![[Pasted image 20261110192527.png|479]](like this)
- Create the game file and program the algorithm. Tweak the rules to the desired effect.
- Program the camera functionality
	- Fixed camera
	- Generated camera in every room
	- "no signal" and camera raycast
- When all functionality exists, test web build
- If web build is stable, go back in and refine existing assets to solidify theme. 
