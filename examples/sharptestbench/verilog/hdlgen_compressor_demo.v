`timescale 1ns/1ps
module hdlgen_compressor_demo (input wire clk, input wire rst, input wire in_valid,
    input wire signed [15:0] in_0,
    input wire signed [15:0] in_1,
    input wire signed [15:0] in_2,
    input wire signed [15:0] in_3,
    input wire signed [15:0] in_4,
    input wire signed [15:0] in_5,
    input wire signed [15:0] in_6,
    output reg out_valid, output reg signed [19:0] sum_out);
    wire signed [19:0] l0_0 = {{4{in_0[15]}}, in_0};
    wire signed [19:0] l0_1 = {{4{in_1[15]}}, in_1};
    wire signed [19:0] l0_2 = {{4{in_2[15]}}, in_2};
    wire signed [19:0] l0_3 = {{4{in_3[15]}}, in_3};
    wire signed [19:0] l0_4 = {{4{in_4[15]}}, in_4};
    wire signed [19:0] l0_5 = {{4{in_5[15]}}, in_5};
    wire signed [19:0] l0_6 = {{4{in_6[15]}}, in_6};
    wire signed [19:0] l1_0 = l0_0 + l0_1;
    wire signed [19:0] l1_1 = l0_2 + l0_3;
    wire signed [19:0] l1_2 = l0_4 + l0_5;
    wire signed [19:0] l1_3 = l0_6;
    wire signed [19:0] l2_0 = l1_0 + l1_1;
    wire signed [19:0] l2_1 = l1_2 + l1_3;
    wire signed [19:0] l3_0 = l2_0 + l2_1;
    always @(posedge clk) begin if (rst) begin out_valid <= 0; sum_out <= 0; end else begin out_valid <= in_valid; sum_out <= l3_0; end end
endmodule
