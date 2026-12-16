`timescale 1ns/1ps
module hdlgen_perm_demo (input wire clk, input wire rst, input wire in_valid,
    input wire [15:0] in_0,
    input wire [15:0] in_1,
    input wire [15:0] in_2,
    input wire [15:0] in_3,
    input wire [15:0] in_4,
    input wire [15:0] in_5,
    input wire [15:0] in_6,
    input wire [15:0] in_7,
    output reg out_valid,
    output reg [15:0] out_0,
    output reg [15:0] out_1,
    output reg [15:0] out_2,
    output reg [15:0] out_3,
    output reg [15:0] out_4,
    output reg [15:0] out_5,
    output reg [15:0] out_6,
    output reg [15:0] out_7
);
    always @(posedge clk) begin
        if (rst) begin out_valid <= 1'b0;
            out_0 <= 16'd0;
            out_1 <= 16'd0;
            out_2 <= 16'd0;
            out_3 <= 16'd0;
            out_4 <= 16'd0;
            out_5 <= 16'd0;
            out_6 <= 16'd0;
            out_7 <= 16'd0;
        end else begin out_valid <= in_valid;
            out_0 <= in_0;
            out_2 <= in_1;
            out_4 <= in_2;
            out_6 <= in_3;
            out_1 <= in_4;
            out_3 <= in_5;
            out_5 <= in_6;
            out_7 <= in_7;
        end
    end
endmodule
