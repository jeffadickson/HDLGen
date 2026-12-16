`timescale 1ns/1ps
module hdlgen_cordic_demo (input wire clk, input wire rst, input wire in_valid,
    input wire signed [15:0] x_in, input wire signed [15:0] y_in, input wire signed [15:0] z_in,
    output wire out_valid, output wire signed [15:0] x_out, output wire signed [15:0] y_out, output wire signed [15:0] z_out);
    wire v_0 = in_valid; wire signed [15:0] x_0 = x_in, y_0 = y_in, z_0 = z_in;
    reg v_1; reg signed [15:0] x_1, y_1, z_1;
    always @(posedge clk) begin
        if (rst) begin v_1 <= 0; x_1 <= 0; y_1 <= 0; z_1 <= 0; end
        else begin v_1 <= v_0;
            if (z_0 >= 0) begin x_1 <= x_0 - (y_0 >>> 0); y_1 <= y_0 + (x_0 >>> 0); z_1 <= z_0 - 16'sd8192; end
            else begin x_1 <= x_0 + (y_0 >>> 0); y_1 <= y_0 - (x_0 >>> 0); z_1 <= z_0 + 16'sd8192; end
        end
    end
    reg v_2; reg signed [15:0] x_2, y_2, z_2;
    always @(posedge clk) begin
        if (rst) begin v_2 <= 0; x_2 <= 0; y_2 <= 0; z_2 <= 0; end
        else begin v_2 <= v_1;
            if (z_1 >= 0) begin x_2 <= x_1 - (y_1 >>> 1); y_2 <= y_1 + (x_1 >>> 1); z_2 <= z_1 - 16'sd4836; end
            else begin x_2 <= x_1 + (y_1 >>> 1); y_2 <= y_1 - (x_1 >>> 1); z_2 <= z_1 + 16'sd4836; end
        end
    end
    reg v_3; reg signed [15:0] x_3, y_3, z_3;
    always @(posedge clk) begin
        if (rst) begin v_3 <= 0; x_3 <= 0; y_3 <= 0; z_3 <= 0; end
        else begin v_3 <= v_2;
            if (z_2 >= 0) begin x_3 <= x_2 - (y_2 >>> 2); y_3 <= y_2 + (x_2 >>> 2); z_3 <= z_2 - 16'sd2555; end
            else begin x_3 <= x_2 + (y_2 >>> 2); y_3 <= y_2 - (x_2 >>> 2); z_3 <= z_2 + 16'sd2555; end
        end
    end
    reg v_4; reg signed [15:0] x_4, y_4, z_4;
    always @(posedge clk) begin
        if (rst) begin v_4 <= 0; x_4 <= 0; y_4 <= 0; z_4 <= 0; end
        else begin v_4 <= v_3;
            if (z_3 >= 0) begin x_4 <= x_3 - (y_3 >>> 3); y_4 <= y_3 + (x_3 >>> 3); z_4 <= z_3 - 16'sd1297; end
            else begin x_4 <= x_3 + (y_3 >>> 3); y_4 <= y_3 - (x_3 >>> 3); z_4 <= z_3 + 16'sd1297; end
        end
    end
    reg v_5; reg signed [15:0] x_5, y_5, z_5;
    always @(posedge clk) begin
        if (rst) begin v_5 <= 0; x_5 <= 0; y_5 <= 0; z_5 <= 0; end
        else begin v_5 <= v_4;
            if (z_4 >= 0) begin x_5 <= x_4 - (y_4 >>> 4); y_5 <= y_4 + (x_4 >>> 4); z_5 <= z_4 - 16'sd651; end
            else begin x_5 <= x_4 + (y_4 >>> 4); y_5 <= y_4 - (x_4 >>> 4); z_5 <= z_4 + 16'sd651; end
        end
    end
    reg v_6; reg signed [15:0] x_6, y_6, z_6;
    always @(posedge clk) begin
        if (rst) begin v_6 <= 0; x_6 <= 0; y_6 <= 0; z_6 <= 0; end
        else begin v_6 <= v_5;
            if (z_5 >= 0) begin x_6 <= x_5 - (y_5 >>> 5); y_6 <= y_5 + (x_5 >>> 5); z_6 <= z_5 - 16'sd326; end
            else begin x_6 <= x_5 + (y_5 >>> 5); y_6 <= y_5 - (x_5 >>> 5); z_6 <= z_5 + 16'sd326; end
        end
    end
    reg v_7; reg signed [15:0] x_7, y_7, z_7;
    always @(posedge clk) begin
        if (rst) begin v_7 <= 0; x_7 <= 0; y_7 <= 0; z_7 <= 0; end
        else begin v_7 <= v_6;
            if (z_6 >= 0) begin x_7 <= x_6 - (y_6 >>> 6); y_7 <= y_6 + (x_6 >>> 6); z_7 <= z_6 - 16'sd163; end
            else begin x_7 <= x_6 + (y_6 >>> 6); y_7 <= y_6 - (x_6 >>> 6); z_7 <= z_6 + 16'sd163; end
        end
    end
    reg v_8; reg signed [15:0] x_8, y_8, z_8;
    always @(posedge clk) begin
        if (rst) begin v_8 <= 0; x_8 <= 0; y_8 <= 0; z_8 <= 0; end
        else begin v_8 <= v_7;
            if (z_7 >= 0) begin x_8 <= x_7 - (y_7 >>> 7); y_8 <= y_7 + (x_7 >>> 7); z_8 <= z_7 - 16'sd81; end
            else begin x_8 <= x_7 + (y_7 >>> 7); y_8 <= y_7 - (x_7 >>> 7); z_8 <= z_7 + 16'sd81; end
        end
    end
    assign out_valid = v_8; assign x_out = x_8; assign y_out = y_8; assign z_out = z_8;
endmodule
