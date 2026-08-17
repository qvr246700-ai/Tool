MODULE TestModule
	PERS tooldata MyTool:=[TRUE,[[31.792631019,0,229.638935148],[0.945518576,0,0.325568154,0]],[1,[0,0,1],[1,0,0,0],0,0,0]];
	CONST robtarget pHome:=[[457.69,0.00,160.96],[8.42541E-10,6.54965E-38,-1,-1.47236E-38],[0,0,0,1],[9E+09,9E+09,9E+09,9E+09,9E+09,9E+09]];
	CONST robtarget pPickUp:=[[511.71,-49.12,357.06],[0.0154166,-0.703956,-0.00062431,-0.710076],[-1,-1,2,1],[9E+09,9E+09,9E+09,9E+09,9E+09,9E+09]];
	CONST robtarget pPutDown:=[[394.10,229.01,362.33],[0.0153937,-0.703957,-0.000615013,-0.710075],[0,0,1,1],[9E+09,9E+09,9E+09,9E+09,9E+09,9E+09]];

	PERS bool FlgFinish:=TRUE;
	PERS num Angle:=0.1234;

	VAR socketdev client_socket;
	VAR string receive_string;

	PROC main()
		VelSet 10,100;
		AccSet 10,10;
		!MoveJ pHome, v1000, z100, MyTool;
		MoveJ Offs(pPickUp,0,0,100),v1000,z100,tool0;
		MoveL pPickUp,v1000,fine,tool0;
		Set doCloseClamp;
		WaitTime 0.5;
		MoveL Offs(pPickUp,0,0,100),v1000,z100,tool0;
		!MoveJ pHome, v1000, z100, tool0;
		MoveJ Offs(pPutDown,0,0,100),v1000,z100,tool0;
		MoveL pPutDown,v1000,fine,tool0;
		Reset doCloseClamp;
		WaitTime 0.5;
		MoveL Offs(pPutDown,0,0,100),v1000,z100,tool0;
		Stop;
	ENDPROC

	PROC TestSocket()
		SocketClose client_socket;
		SocketCreate client_socket;
		SocketConnect client_socket,"192.168.1.134",6000;

		SocketSend client_socket\Str:="Hello server";
		SocketReceive client_socket\Str:=receive_string;

		SocketClose client_socket;
	ENDPROC

ENDMODULE